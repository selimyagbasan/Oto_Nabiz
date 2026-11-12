using System.Data;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// İş mantığı katmanı: servis iş akışlarının tamamı burada, tek bir işlem (transaction)
/// içinde yürütülür. Controller'lar yalnızca bu sınıfı çağırır; veritabanına
/// generic <see cref="IRepository{T}"/> üzerinden erişilir.
/// </summary>
public class Workshop(AppDbContext db)
{
    /// <summary>Sabit SQL metni: kullanıcı girdisi içermez (zaman aşımı derleme zamanı sabitidir).</summary>
    private const string WriteLockSql =
        "DECLARE @r int; " +
        "EXEC @r=sp_getapplock @Resource=N'OtoNabiz.Write', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; " +
        "IF @r<0 THROW 51000, 'Workshop busy', 1;";

    private const int MinServiceYear = 2000;

    // ---------- Ortak yardımcılar ----------

    /// <summary>
    /// Tüm yazma işlemlerini SQL uygulama kilidiyle sıraya koyar. Kilit veritabanında
    /// tutulduğu için birden fazla istemci/sunucu sürecinde de geçerlidir.
    /// </summary>
    public async Task<T> Write<T>(Func<Task<T>> action)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlRawAsync(WriteLockSql);
        var result = await action();
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }

    public Task<T> Find<T>(int id) where T : Entity => db.Repository<T>().GetAsync(id);

    /// <summary>İstemcinin gördüğü sürüm güncel değilse işlemi reddeder.</summary>
    public static void Check(Entity x, Guid version)
    {
        if (version == Guid.Empty || x.Version != version)
            throw new BusinessException("Kayıt değişmiş. Listeyi yenileyip tekrar deneyin.", 409);
    }

    private static void EnsureActive(IActivatable x, string message)
    {
        if (!x.Active) throw new BusinessException(message);
    }

    private static void EnsureMoney(decimal value)
    {
        if (decimal.Round(value, 2) != value)
            throw new BusinessException("Fiyat en fazla iki ondalık içerebilir.");
    }

    /// <summary>Yeni kayıtsa ekler, varsa sürümünü kontrol ederek getirir.</summary>
    private async Task<T> LoadOrCreate<T>(int? id, Guid version) where T : Entity, new()
    {
        if (!id.HasValue)
        {
            var created = new T();
            db.Repository<T>().Add(created);
            return created;
        }
        var existing = await Find<T>(id.Value);
        Check(existing, version);
        return existing;
    }

    // ---------- Müşteri ----------

    public Task<int> SaveCustomer(int? id, CustomerInput p) => Write(async () =>
    {
        var x = await LoadOrCreate<Customer>(id, p.Version);
        if (!p.Active && id.HasValue && await db.Vehicles.AnyAsync(v => v.CustomerId == x.Id && v.Active))
            throw new BusinessException("Önce müşterinin aktif araçlarını pasife alın.");

        x.Name = p.Name;
        x.Phone = p.Phone.Trim();
        x.Notes = p.Notes?.Trim() ?? "";
        x.Active = p.Active;
        await db.SaveChangesAsync();
        return x.Id;
    });

    // ---------- Araç ----------

    public Task<int> SaveVehicle(int? id, VehicleInput p) => Write(async () =>
    {
        var customer = await Find<Customer>(p.CustomerId);
        if (p.Active) EnsureActive(customer, "Müşteri pasif.");
        if (p.Year > DateTime.Today.Year + 1) throw new BusinessException("Model yılı geçersiz.");

        var x = await LoadOrCreate<Vehicle>(id, p.Version);
        if (id.HasValue) await ValidateVehicleUpdate(x, p);

        var plate = Vehicle.NormalizePlate(p.Plate);
        if (await db.Vehicles.AnyAsync(v => v.Plate == plate && v.Id != x.Id))
            throw new BusinessException("Plaka zaten kayıtlı.", 409);

        x.CustomerId = p.CustomerId;
        x.Plate = plate;
        x.Brand = p.Brand.Trim();
        x.Model = p.Model.Trim();
        x.Year = p.Year;
        x.Mileage = p.Mileage;
        x.Active = p.Active;
        await db.SaveChangesAsync();
        return x.Id;
    });

    private async Task ValidateVehicleUpdate(Vehicle x, VehicleInput p)
    {
        if (p.Mileage < x.Mileage) throw new BusinessException("Güncel kilometre geriye alınamaz.");
        var hasOpenOrder = await db.Orders.AnyAsync(o => o.VehicleId == x.Id && o.Status == OrderStatus.Open);
        if (!p.Active && hasOpenOrder) throw new BusinessException("Açık servis bulunan araç pasife alınamaz.");
    }

    // ---------- Parça ve stok ----------

    public Task<int> SavePart(int? id, PartInput p) => Write(async () =>
    {
        EnsureMoney(p.SalePrice);
        var x = await LoadOrCreate<Part>(id, p.Version);
        if (id.HasValue && x.Unit != p.Unit && await db.StockMovements.AnyAsync(m => m.PartId == x.Id))
            throw new BusinessException("Hareketi olan parçanın birimi değiştirilemez.");

        var code = p.Code.Trim().ToUpperInvariant();
        if (await db.Parts.AnyAsync(v => v.Code == code && v.Id != x.Id))
            throw new BusinessException("Parça kodu zaten kayıtlı.", 409);

        x.Unit = p.Unit;
        if (!x.FitsUnit(p.MinStock)) throw new BusinessException("Kritik stok miktarı birime uygun değil.");
        x.Code = code;
        x.Name = p.Name.Trim();
        x.MinStock = p.MinStock;
        x.SalePrice = p.SalePrice;
        x.Active = p.Active;
        await db.SaveChangesAsync();
        return x.Id;
    });

    /// <summary>Stok girişi (pozitif) veya yönetici düzeltmesi (+/-). Aynı istek kimliği tekrar işlenmez.</summary>
    public Task<int> Stock(int id, StockInput p, bool correction, string user) => Write(async () =>
    {
        if (p.RequestId == Guid.Empty) throw new BusinessException("İşlem kimliği gerekli.");
        var previous = await db.StockMovements.SingleOrDefaultAsync(m => m.RequestId == p.RequestId);
        if (previous != null) return SameRequestOrThrow(previous, id, p, user);

        var part = await Find<Part>(id);
        Check(part, p.Version);
        EnsureActive(part, "Parça pasif.");
        if (!correction && p.Quantity <= 0) throw new BusinessException("Stok girişi pozitif olmalıdır.");

        part.ChangeStock(p.Quantity);
        var movement = new StockMovement
        {
            RequestId = p.RequestId,
            PartId = id,
            Quantity = p.Quantity,
            Note = p.Note.Trim(),
            CreatedBy = user
        };
        db.Add(movement);
        await db.SaveChangesAsync();
        return movement.Id;
    });

    private static int SameRequestOrThrow(StockMovement old, int partId, StockInput p, string user)
    {
        var same = old.PartId == partId && old.Quantity == p.Quantity && old.CreatedBy == user && old.Note == p.Note.Trim();
        return same ? old.Id : throw new BusinessException("İşlem kimliği başka harekette kullanılmış.", 409);
    }

    // ---------- Servis kayıtları ----------

    public IQueryable<WorkOrder> Orders() =>
        db.Orders.Include(o => o.Vehicle).ThenInclude(v => v.Customer).Include(o => o.Lines);

    public async Task<WorkOrder> Order(int id) =>
        await Orders().SingleOrDefaultAsync(o => o.Id == id) ?? throw new BusinessException("Servis bulunamadı.", 404);

    public Task<int> SaveOrder(int? id, OrderInput p, string user) => Write(async () =>
    {
        if (p.Date.Date > DateTime.Today || p.Date.Year < MinServiceYear) throw new BusinessException("Servis tarihi geçersiz.");
        var car = await db.Vehicles.Include(v => v.Customer).SingleOrDefaultAsync(v => v.Id == p.VehicleId)
            ?? throw new BusinessException("Araç bulunamadı.", 404);
        if (!car.Active || !car.Customer.Active) throw new BusinessException("Araç ve müşteri aktif olmalıdır.");

        var x = id.HasValue ? await Order(id.Value) : new WorkOrder { CreatedBy = user };
        if (id.HasValue)
        {
            Check(x, p.Version);
            x.EnsureOpen();
            if (x.VehicleId != p.VehicleId) throw new BusinessException("Servisin aracı değiştirilemez.");
        }
        else db.Add(x);

        await EnsureMileageFitsHistory(car.Id, x.Id, p);
        x.VehicleId = p.VehicleId;
        x.Date = p.Date.Date;
        x.Mileage = p.Mileage;
        x.Complaint = p.Complaint.Trim();
        x.Findings = p.Findings?.Trim() ?? "";
        car.RecordMileage(p.Mileage);
        await db.SaveChangesAsync();
        return x.Id;
    });

    /// <summary>Kabul kilometresi, tarih sırasına göre önceki ve sonraki servislerle çelişmemelidir.</summary>
    private async Task EnsureMileageFitsHistory(int vehicleId, int orderId, OrderInput p)
    {
        var others = db.Orders.Where(o => o.VehicleId == vehicleId && o.Id != orderId && o.Status != OrderStatus.Cancelled);
        var earlier = await others.Where(o => o.Date <= p.Date.Date).Select(o => (int?)o.Mileage).MaxAsync() ?? 0;
        var later = await others.Where(o => o.Date > p.Date.Date).Select(o => (int?)o.Mileage).MinAsync();
        if (p.Mileage < earlier || later.HasValue && p.Mileage > later.Value)
            throw new BusinessException("Kilometre tarih sıralı servis geçmişiyle uyumsuz.");
    }

    public Task<int> SaveLine(int orderId, int? lineId, LineInput p) => Write(async () =>
    {
        var order = await Order(orderId);
        Check(order, p.Version);
        order.EnsureOpen();
        if (decimal.Round(p.Quantity, 3) != p.Quantity) throw new BusinessException("Miktar en fazla üç ondalık içerebilir.");

        var line = lineId.HasValue ? FindLine(order, lineId.Value, p.Kind) : CreateLine(order, p.Kind);
        if (line is ParcaKalemi partLine) await ApplyPart(partLine, p, isNew: !lineId.HasValue);
        else
        {
            EnsureMoney(p.UnitPrice);
            line.UnitPrice = p.UnitPrice;
        }

        line.Description = p.Description.Trim();
        line.Quantity = p.Quantity;
        db.Entry(order).Property(o => o.Version).IsModified = true;
        await db.SaveChangesAsync();
        return line.Id;
    });

    private static ServisKalemi FindLine(WorkOrder order, int lineId, string kind)
    {
        var line = order.Lines.SingleOrDefault(l => l.Id == lineId) ?? throw new BusinessException("Satır bulunamadı.", 404);
        if ((line is ParcaKalemi) != (kind == "Part")) throw new BusinessException("Satır türü değiştirilemez.");
        return line;
    }

    /// <summary>Satır türüne göre doğru alt sınıfı oluşturur (çok biçimli nesne üretimi).</summary>
    private static ServisKalemi CreateLine(WorkOrder order, string kind)
    {
        ServisKalemi line = kind == "Part" ? new ParcaKalemi() : new IscilikKalemi();
        order.Lines.Add(line);
        return line;
    }

    /// <summary>Parça satırının fiyatı yalnız yeni satırda veya parça değişince katalogdan alınır.</summary>
    private async Task ApplyPart(ParcaKalemi line, LineInput p, bool isNew)
    {
        var part = await Find<Part>(p.PartId ?? 0);
        EnsureActive(part, "Parça pasif.");
        if (part.Unit == Part.Piece && p.Quantity != decimal.Truncate(p.Quantity))
            throw new BusinessException("Adet tam sayı olmalıdır.");
        if (isNew || line.PartId != part.Id) line.UnitPrice = part.SalePrice;
        line.PartId = part.Id;
    }

    public Task<int> RemoveLine(int orderId, int lineId, Guid version) => Write(async () =>
    {
        var order = await Order(orderId);
        Check(order, version);
        order.EnsureOpen();
        var line = order.Lines.SingleOrDefault(x => x.Id == lineId) ?? throw new BusinessException("Satır bulunamadı.", 404);
        db.Remove(line);
        db.Entry(order).Property(x => x.Version).IsModified = true;
        return orderId;
    });

    /// <summary>Servisi tamamlar ve kullanılan parçaları tek işlemde stoktan düşer. Tekrar çağrı stok düşmez.</summary>
    public Task<int> Complete(int id, Guid version, string user) => Write(async () =>
    {
        var order = await Order(id);
        if (order.Status == OrderStatus.Completed) return id;
        Check(order, version);
        order.Complete();

        var usedParts = order.Lines.OfType<ParcaKalemi>().GroupBy(x => x.PartId).OrderBy(x => x.Key);
        foreach (var group in usedParts)
            await ConsumePart(group.Key, group.Sum(x => x.Quantity), id, user);
        return id;
    });

    private async Task ConsumePart(int partId, decimal quantity, int orderId, string user)
    {
        var part = await Find<Part>(partId);
        if (!part.Active) throw new BusinessException("Kullanılan parça pasife alınmış.", 409);
        part.ChangeStock(-quantity);
        db.Add(new StockMovement
        {
            RequestId = Guid.NewGuid(),
            PartId = part.Id,
            WorkOrderId = orderId,
            Quantity = -quantity,
            Note = $"Servis #{orderId}",
            CreatedBy = user
        });
    }

    public Task<int> Cancel(int id, Guid version) => Write(async () =>
    {
        var order = await Order(id);
        Check(order, version);
        order.Cancel();
        return id;
    });

    public Task<int> Pay(int id, PaymentInput p) => Write(async () =>
    {
        var order = await Order(id);
        Check(order, p.Version);
        order.SetPaid(p.Paid);
        return id;
    });

    // ---------- Bakım planı ----------

    public Task<int> SaveMaintenance(int? id, MaintenanceInput p) => Write(async () =>
    {
        EnsureActive(await Find<Vehicle>(p.VehicleId), "Araç pasif.");
        if (p.DueDate == null && p.DueMileage == null) throw new BusinessException("Bakım tarihi veya kilometresi gerekli.");

        var x = await LoadOrCreate<MaintenancePlan>(id, p.Version);
        x.VehicleId = p.VehicleId;
        x.Title = p.Title.Trim();
        x.DueDate = p.DueDate?.Date;
        x.DueMileage = p.DueMileage;
        x.Done = p.Done;
        await db.SaveChangesAsync();
        return x.Id;
    });

    // ---------- Silme ----------

    /// <summary>Geçmişi olan kayıt silinmez; kullanıcı pasife almaya yönlendirilir.</summary>
    public Task<int> Delete<T>(int id, Guid version) where T : Entity => Write(async () =>
    {
        var repository = db.Repository<T>();
        var x = await repository.GetAsync(id);
        Check(x, version);
        if (await HasHistory(x)) throw new BusinessException("Geçmişi bulunan kayıt silinemez; pasife alın.", 409);
        repository.Remove(x);
        return id;
    });

    private async Task<bool> HasHistory(Entity x) => x switch
    {
        Customer c => await db.Vehicles.AnyAsync(v => v.CustomerId == c.Id),
        Vehicle v => await db.Orders.AnyAsync(o => o.VehicleId == v.Id) || await db.Maintenance.AnyAsync(m => m.VehicleId == v.Id),
        Part p => await db.StockMovements.AnyAsync(m => m.PartId == p.Id) || await db.Lines.OfType<ParcaKalemi>().AnyAsync(l => l.PartId == p.Id),
        _ => false
    };

    // ---------- DTO dönüşümü ----------

    public static OrderDto Dto(WorkOrder o) => new(
        o.Id, o.VehicleId, o.Vehicle.Plate, o.Vehicle.Customer.Name, o.Date, o.Mileage,
        o.Complaint, o.Findings, o.Status.ToString(), o.Paid, o.PaidAt, o.Total, o.Version,
        o.Lines.Select(LineDto).ToList());

    private static LineDto LineDto(ServisKalemi l) => new(
        l.Id, l is ParcaKalemi ? "Part" : "Labor", (l as ParcaKalemi)?.PartId,
        l.Description, l.Quantity, l.UnitPrice, l.TutarHesapla());
}
