using Microsoft.EntityFrameworkCore;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// <c>--demo-records</c>: mevcut verinin yanına sentetik örnek müşteri, araç, parça, servis ve bakım planı ekler.
/// Var olan kayıtları değiştirmez; örnekler zaten eklenmişse hiçbir şey yapmaz.
/// </summary>
public static class DemoRecords
{
    private const string Author = "demo";
    private const string Note = "Sentetik örnek kayıt.";
    private const string MarkerPlate = "34DEMO002";
    private const int OpeningDaysAgo = 120;

    /// <returns>Kayıtlar eklendiyse true, daha önce eklenmişse false.</returns>
    public static async Task<bool> Run(AppDbContext db)
    {
        if (await db.Vehicles.AnyAsync(v => v.Plate == MarkerPlate)) return false;
        await using var transaction = await db.Database.BeginTransactionAsync();

        var ayse = Person("Ayşe Örnek", "05000000002");
        var mehmet = Person("Mehmet Deneme", "05000000003");
        var zeynep = Person("Zeynep Örnek", "05000000004");
        var filo = Person("Örnek Filo Ltd.", "05000000005");

        var egea = Car(ayse, MarkerPlate, "Fiat", "Egea", 2021, 48_200);
        var corolla = Car(mehmet, "06DEMO003", "Toyota", "Corolla", 2019, 91_500);
        var golf = Car(zeynep, "35DEMO004", "Volkswagen", "Golf", 2017, 134_800);
        var transit = Car(filo, "23DEMO005", "Ford", "Transit", 2020, 176_300);
        var doblo = Car(filo, "23DEMO006", "Fiat", "Doblo", 2022, 62_750);

        var balata = Stocked(db, "BALATA-ON", "Ön fren balatası", Part.Piece, opening: 12, min: 4, price: 1_450);
        var aku = Stocked(db, "AKU-60AH", "Akü 60 Ah", Part.Piece, opening: 3, min: 2, price: 3_200);
        var hava = Stocked(db, "FILTRE-HAVA", "Hava filtresi", Part.Piece, opening: 15, min: 5, price: 380);
        var antifriz = Stocked(db, "ANTIFRIZ", "Antifriz", Part.Litre, opening: 20, min: 6, price: 180);
        var silecek = Stocked(db, "SILECEK-SET", "Silecek takımı", Part.Piece, opening: 10, min: 3, price: 520);

        Completed(db, golf, 96, 128_400, "Frenden ses geliyor", "Ön balatalar aşınmış, değiştirildi.", paid: true, Used(balata, 1), Labor("Fren işçiliği", 900));
        Completed(db, transit, 74, 168_900, "Araç sabah çalışmıyor", "Akü değiştirildi, şarj sistemi kontrol edildi.", paid: true, Used(aku, 1), Labor("Elektrik kontrolü", 600));
        Completed(db, corolla, 51, 88_700, "Motor hararet yapıyor", "Soğutma sıvısı tamamlandı, kaçak bulunmadı.", paid: true, Used(antifriz, 4.5m), Labor("Soğutma sistemi kontrolü", 750));
        Completed(db, egea, 33, 46_900, "Kış bakımı", "Hava filtresi ve silecekler değiştirildi.", paid: true, Used(hava, 1), Used(silecek, 1), Labor("Kış bakımı işçiliği", 650));
        Completed(db, doblo, 12, 61_900, "Fren pedalı titriyor", "Balata değişti, diskler kontrol edildi.", paid: false, Used(balata, 1), Labor("Fren işçiliği", 950));
        Add(db, Order(corolla, 20, 90_600, "Klima bakımı", "Müşteri randevuyu iptal etti.", Labor("Klima kontrolü", 500)), OrderStatus.Cancelled);
        Add(db, Order(golf, 1, 134_800, "Ön takımdan ses geliyor", "", Labor("Ön takım kontrolü", 850)), OrderStatus.Open);
        Add(db, Order(transit, 0, 176_300, "Akü zayıf, silecekler iz bırakıyor", "", Used(aku, 1), Used(silecek, 1), Labor("Montaj", 400)), OrderStatus.Open);

        db.AddRange(
            Plan(egea, "Periyodik bakım", dueInDays: 25, dueMileage: 60_000),
            Plan(golf, "Triger seti kontrolü", dueInDays: -5, dueMileage: 135_000),
            Plan(transit, "Fren hidroliği değişimi", dueInDays: 10, dueMileage: null));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    private static Customer Person(string name, string phone) => new() { Name = name, Phone = phone, Notes = Note };

    private static Vehicle Car(Customer owner, string plate, string brand, string model, int year, int mileage) =>
        new() { Customer = owner, Plate = plate, Brand = brand, Model = model, Year = year, Mileage = mileage };

    private static Part Stocked(AppDbContext db, string code, string name, string unit, decimal opening, decimal min, decimal price)
    {
        var part = new Part { Code = code, Name = name, Unit = unit, MinStock = min, SalePrice = price };
        part.ChangeStock(opening);
        db.Add(Movement(part, opening, "Örnek açılış stoku", DaysAgo(OpeningDaysAgo)));
        return part;
    }

    private static ParcaKalemi Used(Part part, decimal quantity) =>
        new() { Part = part, Description = part.Name, Quantity = quantity, UnitPrice = part.SalePrice };

    private static IscilikKalemi Labor(string description, decimal price) =>
        new() { Description = description, Quantity = 1, UnitPrice = price };

    private static WorkOrder Order(Vehicle car, int daysAgo, int mileage, string complaint, string findings, params ServisKalemi[] lines) => new()
    {
        Vehicle = car,
        Date = DateTime.Today.AddDays(-daysAgo),
        Mileage = mileage,
        Complaint = complaint,
        Findings = findings,
        CreatedBy = Author,
        Lines = [.. lines]
    };

    private static void Add(AppDbContext db, WorkOrder order, OrderStatus status)
    {
        order.Status = status;
        db.Add(order);
    }

    /// <summary>Tamamlanan servisi ekler; kullanılan parçaları gerçek akıştaki gibi stoktan düşer.</summary>
    private static void Completed(AppDbContext db, Vehicle car, int daysAgo, int mileage, string complaint, string findings, bool paid, params ServisKalemi[] lines)
    {
        var order = Order(car, daysAgo, mileage, complaint, findings, lines);
        var at = DaysAgo(daysAgo);
        order.CompletedAt = at;
        order.Paid = paid;
        order.PaidAt = paid ? at : null;
        Add(db, order, OrderStatus.Completed);
        foreach (var line in lines.OfType<ParcaKalemi>())
        {
            line.Part.ChangeStock(-line.Quantity);
            db.Add(Movement(line.Part, -line.Quantity, "Örnek geçmiş servis", at, order));
        }
    }

    private static MaintenancePlan Plan(Vehicle car, string title, int dueInDays, int? dueMileage) =>
        new() { Vehicle = car, Title = title, DueDate = DateTime.Today.AddDays(dueInDays), DueMileage = dueMileage };

    private static StockMovement Movement(Part part, decimal quantity, string note, DateTimeOffset at, WorkOrder? order = null) => new()
    {
        RequestId = Guid.NewGuid(),
        Part = part,
        WorkOrder = order,
        Quantity = quantity,
        Note = note,
        CreatedBy = Author,
        CreatedAt = at
    };

    private static DateTimeOffset DaysAgo(int days) => new(DateTime.Today.AddDays(-days));
}
