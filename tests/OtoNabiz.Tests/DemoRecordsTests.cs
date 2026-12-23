using Microsoft.EntityFrameworkCore;
using OtoNabiz.Api;
using OtoNabiz.Core;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Mevcut verinin yanına eklenen örnek kayıtların (<c>--demo-records</c>) testleri.</summary>
public class DemoRecordsTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Records_are_added_once_next_to_existing_data()
    {
        await app.Db(async db => { await DemoSeed.Run(db); return true; });

        Assert.True(await app.Db(DemoRecords.Run));
        Assert.False(await app.Db(DemoRecords.Run));

        Assert.Equal(5, await app.Db(db => db.Customers.CountAsync()));
        Assert.Equal(6, await app.Db(db => db.Vehicles.CountAsync()));
        Assert.Equal(12, await app.Db(db => db.Orders.CountAsync()));
        Assert.Equal(3, await app.Db(db => db.Orders.CountAsync(o => o.Status == OrderStatus.Open)));

        // Her parçanın stoğu hareketlerinin toplamına eşit olmalı.
        var parts = await app.Db(db => db.Parts.ToListAsync());
        var movements = await app.Db(db => db.StockMovements.ToListAsync());
        Assert.All(parts, p => Assert.Equal(movements.Where(m => m.PartId == p.Id).Sum(m => m.Quantity), p.Stock));
    }
}
