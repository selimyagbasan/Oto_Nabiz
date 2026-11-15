using Microsoft.EntityFrameworkCore;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// Sunum için sentetik demo verisi: bir müşteri, bir araç, iki parça, bir açık servis,
/// üç geçmiş servis ve bir bakım planı. Yalnızca müşteri tablosu boşken çalışır.
/// </summary>
public static class DemoSeed
{
    private const int CurrentMileage = 65_000;
    private const int HistoryMonths = 3;

    public static async Task Run(AppDbContext db)
    {
        if (await db.Customers.AnyAsync()) return;
        await using var transaction = await db.Database.BeginTransactionAsync();

        var customer = new Customer { Name = "Demo Müşteri", Phone = "00000000000", Notes = "Tamamen sentetik demo kaydı." };
        var car = new Vehicle { Customer = customer, Plate = "23DEMO001", Brand = "Renault", Model = "Clio", Year = 2020, Mileage = CurrentMileage };
        var oil = new Part { Code = "YAG-5W30", Name = "Motor yağı 5W-30", Unit = Part.Litre, MinStock = 10, SalePrice = 400 };
        var filter = new Part { Code = "FILTRE-001", Name = "Yağ filtresi", Unit = Part.Piece, MinStock = 6, SalePrice = 250 };
        db.AddRange(car, oil, filter);
        await db.SaveChangesAsync();

        var openingDate = DateTimeOffset.Now.AddMonths(-4);
        oil.ChangeStock(25);
        filter.ChangeStock(8);
        db.AddRange(Movement(oil, 25, "Demo açılış stoku", openingDate), Movement(filter, 8, "Demo açılış stoku", openingDate));

        db.Add(new WorkOrder
        {
            VehicleId = car.Id,
            Date = DateTime.Today,
            Mileage = CurrentMileage,
            Complaint = "Periyodik bakım talebi",
            CreatedBy = "demo",
            Lines = MaintenanceLines(oil, filter, oilPrice: 400, filterPrice: 250, laborPrice: 750)
        });
        db.Add(new MaintenancePlan
        {
            VehicleId = car.Id,
            Title = "Demo bakım kontrolü (servisçe belirlenen eşik)",
            DueDate = DateTime.Today.AddDays(-1),
            DueMileage = CurrentMileage
        });

        for (var month = HistoryMonths; month >= 1; month--) AddHistoricalService(db, car, oil, filter, month);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static void AddHistoricalService(AppDbContext db, Vehicle car, Part oil, Part filter, int monthsAgo)
    {
        var date = DateTime.Today.AddMonths(-monthsAgo);
        var isPaid = monthsAgo > 1;
        var completed = new WorkOrder
        {
            VehicleId = car.Id,
            Date = date,
            Mileage = CurrentMileage - monthsAgo * 3000,
            Complaint = "Sentetik geçmiş bakım kaydı",
            Findings = "Yağ ve filtre değiştirildi.",
            CreatedBy = "demo",
            Status = OrderStatus.Completed,
            CompletedAt = new DateTimeOffset(date),
            Paid = isPaid,
            PaidAt = isPaid ? new DateTimeOffset(date) : null,
            Lines = MaintenanceLines(oil, filter, oilPrice: 350, filterPrice: 200, laborPrice: 500 + monthsAgo * 100)
        };
        db.Add(completed);
        oil.ChangeStock(-4);
        filter.ChangeStock(-1);
        db.AddRange(
            Movement(oil, -4, "Demo geçmiş servis", new DateTimeOffset(date), completed),
            Movement(filter, -1, "Demo geçmiş servis", new DateTimeOffset(date), completed));
    }

    private static List<ServisKalemi> MaintenanceLines(Part oil, Part filter, decimal oilPrice, decimal filterPrice, decimal laborPrice) =>
    [
        new ParcaKalemi { PartId = oil.Id, Description = oil.Name, Quantity = 4, UnitPrice = oilPrice },
        new ParcaKalemi { PartId = filter.Id, Description = filter.Name, Quantity = 1, UnitPrice = filterPrice },
        new IscilikKalemi { Description = "Bakım işçiliği", Quantity = 1, UnitPrice = laborPrice }
    ];

    private static StockMovement Movement(Part part, decimal quantity, string note, DateTimeOffset at, WorkOrder? order = null) => new()
    {
        RequestId = Guid.NewGuid(),
        PartId = part.Id,
        WorkOrder = order,
        Quantity = quantity,
        Note = note,
        CreatedBy = "demo",
        CreatedAt = at
    };
}
