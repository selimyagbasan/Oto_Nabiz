using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// Servis uygulamasının REST uç noktaları. Okuma işlemleri doğrudan sorgulanır,
/// yazma işlemleri iş kurallarını uygulayan <see cref="Workshop"/> sınıfına devredilir.
/// </summary>
[ApiController, Authorize, Route("api")]
public class WorkshopController(AppDbContext db, Workshop shop) : ControllerBase
{
    private const int MinYear = 2000;
    private const int MaxYear = 2100;
    private string Actor => User.Identity!.Name!;

    // ---------- Müşteriler ----------

    [HttpGet("customers")]
    public Task<List<CustomerDto>> Customers() => db.Customers.AsNoTracking()
        .OrderBy(x => x.Name)
        .Select(x => new CustomerDto(x.Id, x.Name, x.Phone, x.Notes, x.Active, x.Version))
        .ToListAsync();

    [HttpPost("customers")]
    public Task<int> AddCustomer(CustomerInput p) => shop.SaveCustomer(null, p);

    [HttpPut("customers/{id:int}")]
    public Task<int> UpdateCustomer(int id, CustomerInput p) => shop.SaveCustomer(id, p);

    [HttpDelete("customers/{id:int}")]
    public Task<int> DeleteCustomer(int id, [FromQuery] Guid version) => shop.Delete<Customer>(id, version);

    // ---------- Araçlar ----------

    [HttpGet("vehicles")]
    public Task<List<VehicleDto>> Vehicles() => db.Vehicles.AsNoTracking()
        .OrderBy(x => x.Plate)
        .Select(x => new VehicleDto(x.Id, x.CustomerId, x.Customer.Name, x.Plate, x.Brand, x.Model, x.Year, x.Mileage, x.Active, x.Version))
        .ToListAsync();

    [HttpPost("vehicles")]
    public Task<int> AddVehicle(VehicleInput p) => shop.SaveVehicle(null, p);

    [HttpPut("vehicles/{id:int}")]
    public Task<int> UpdateVehicle(int id, VehicleInput p) => shop.SaveVehicle(id, p);

    [HttpDelete("vehicles/{id:int}")]
    public Task<int> DeleteVehicle(int id, [FromQuery] Guid version) => shop.Delete<Vehicle>(id, version);

    // ---------- Parçalar ----------

    [HttpGet("parts")]
    public Task<List<PartDto>> Parts() => db.Parts.AsNoTracking()
        .OrderBy(x => x.Name)
        .Select(x => new PartDto(x.Id, x.Code, x.Name, x.Unit, x.Stock, x.MinStock, x.SalePrice, x.Active, x.Version))
        .ToListAsync();

    [Authorize(Roles = "Admin"), HttpPost("parts")]
    public Task<int> AddPart(PartInput p) => shop.SavePart(null, p);

    [Authorize(Roles = "Admin"), HttpPut("parts/{id:int}")]
    public Task<int> UpdatePart(int id, PartInput p) => shop.SavePart(id, p);

    [Authorize(Roles = "Admin"), HttpDelete("parts/{id:int}")]
    public Task<int> DeletePart(int id, [FromQuery] Guid version) => shop.Delete<Part>(id, version);

    [HttpPost("parts/{id:int}/receipts")]
    public Task<int> Receipt(int id, StockInput p) => shop.Stock(id, p, correction: false, Actor);

    [Authorize(Roles = "Admin"), HttpPost("parts/{id:int}/corrections")]
    public Task<int> Correction(int id, StockInput p) => shop.Stock(id, p, correction: true, Actor);

    [HttpGet("parts/{id:int}/movements")]
    public Task<List<StockDto>> Movements(int id) => db.StockMovements.AsNoTracking()
        .Where(x => x.PartId == id)
        .OrderByDescending(x => x.CreatedAt)
        .Select(x => new StockDto(x.Id, x.PartId, x.Part.Name, x.Quantity, x.Note, x.CreatedBy, x.CreatedAt, x.WorkOrderId))
        .ToListAsync();

    // ---------- Servis kayıtları ----------

    [HttpGet("orders")]
    public async Task<List<OrderDto>> Orders([FromQuery] int? vehicleId)
    {
        var orders = await shop.Orders().AsNoTracking()
            .Where(x => !vehicleId.HasValue || x.VehicleId == vehicleId)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
            .ToListAsync();
        return orders.Select(Workshop.Dto).ToList();
    }

    [HttpGet("orders/{id:int}")]
    public async Task<OrderDto> Order(int id) => Workshop.Dto(await shop.Order(id));

    [HttpPost("orders")]
    public Task<int> AddOrder(OrderInput p) => shop.SaveOrder(null, p, Actor);

    [HttpPut("orders/{id:int}")]
    public Task<int> UpdateOrder(int id, OrderInput p) => shop.SaveOrder(id, p, Actor);

    [HttpPost("orders/{id:int}/lines")]
    public Task<int> AddLine(int id, LineInput p) => shop.SaveLine(id, null, p);

    [HttpPut("orders/{id:int}/lines/{lineId:int}")]
    public Task<int> UpdateLine(int id, int lineId, LineInput p) => shop.SaveLine(id, lineId, p);

    [HttpDelete("orders/{id:int}/lines/{lineId:int}")]
    public Task<int> RemoveLine(int id, int lineId, [FromQuery] Guid version) => shop.RemoveLine(id, lineId, version);

    [HttpPost("orders/{id:int}/complete")]
    public Task<int> Complete(int id, VersionRequest p) => shop.Complete(id, p.Version, Actor);

    [HttpPost("orders/{id:int}/cancel")]
    public Task<int> Cancel(int id, VersionRequest p) => shop.Cancel(id, p.Version);

    [HttpPut("orders/{id:int}/payment")]
    public Task<int> Pay(int id, PaymentInput p) => shop.Pay(id, p);

    // ---------- Bakım planları ----------

    [HttpGet("maintenance")]
    public async Task<List<MaintenanceDto>> Maintenance([FromQuery] int? vehicleId)
    {
        var plans = await db.Maintenance.AsNoTracking().Include(x => x.Vehicle)
            .Where(x => !vehicleId.HasValue || x.VehicleId == vehicleId)
            .OrderBy(x => x.DueDate)
            .ToListAsync();
        var today = DateTime.Today;
        return plans
            .Select(x => new MaintenanceDto(x.Id, x.VehicleId, x.Vehicle.Plate, x.Title, x.DueDate, x.DueMileage, x.Done, x.IsDue(today), x.Version))
            .ToList();
    }

    [HttpPost("maintenance")]
    public Task<int> AddMaintenance(MaintenanceInput p) => shop.SaveMaintenance(null, p);

    [HttpPut("maintenance/{id:int}")]
    public Task<int> UpdateMaintenance(int id, MaintenanceInput p) => shop.SaveMaintenance(id, p);

    [HttpDelete("maintenance/{id:int}")]
    public Task<int> DeleteMaintenance(int id, [FromQuery] Guid version) => shop.Delete<MaintenancePlan>(id, version);

    // ---------- Özet ve raporlar ----------

    [HttpGet("dashboard")]
    public async Task<DashboardDto> Dashboard()
    {
        var unpaid = await shop.Orders().AsNoTracking()
            .Where(x => x.Status == OrderStatus.Completed && !x.Paid)
            .ToListAsync();
        var plans = await db.Maintenance.AsNoTracking().Include(x => x.Vehicle)
            .Where(x => !x.Done && x.Vehicle.Active)
            .ToListAsync();
        var openOrders = await db.Orders.CountAsync(x => x.Status == OrderStatus.Open);
        var lowStock = await db.Parts.CountAsync(x => x.Active && x.Stock <= x.MinStock);
        return new(openOrders, lowStock, plans.Count(x => x.IsDue(DateTime.Today)), unpaid.Sum(x => x.Total));
    }

    /// <summary>Servis toplamı servis tarihine, tahsilat toplamı ödeme tarihine göre hesaplanır.</summary>
    [HttpGet("reports")]
    public async Task<ReportDto> Reports([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        DateRange(from, to);
        var end = to.Date.AddDays(1);
        var completed = shop.Orders().AsNoTracking().Where(x => x.Status == OrderStatus.Completed);
        var orders = await completed.Where(x => x.Date >= from.Date && x.Date < end).ToListAsync();
        var paid = await completed
            .Where(x => x.Paid && x.PaidAt >= new DateTimeOffset(from.Date) && x.PaidAt < new DateTimeOffset(end))
            .ToListAsync();
        var parts = await db.Parts.AsNoTracking().ToDictionaryAsync(x => x.Id);

        var monthly = orders
            .GroupBy(x => x.Date.ToString("yyyy-MM"))
            .OrderBy(x => x.Key)
            .Select(x => new ChartPoint(x.Key, x.Sum(o => o.Total)))
            .ToList();
        var usage = orders
            .SelectMany(x => x.Lines).OfType<ParcaKalemi>()
            .GroupBy(x => x.PartId)
            .Select(x => new PartUsage(parts[x.Key].Name, parts[x.Key].Unit, x.Sum(l => l.Quantity), x.Sum(l => l.TutarHesapla())))
            .ToList();
        return new(orders.Sum(x => x.Total), paid.Sum(x => x.Total), monthly, usage);
    }

    public static void DateRange(DateTime from, DateTime to)
    {
        if (from.Year < MinYear || to.Year > MaxYear || from.Date > to.Date)
            throw new BusinessException("Tarih aralığı geçersiz.");
    }
}
