using OtoNabiz.Contracts;
using OtoNabiz.Desktop;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Genel bakış panelinin hesap kuralları (veritabanı ve arayüz gerektirmez).</summary>
public class DashboardStatsTests
{
    private static readonly DateTime Today = new(2026, 12, 4);

    private static OrderDto Order(int id, DateTime date, string status, bool paid, params LineDto[] lines) =>
        new(id, 1, "34ABC12", "Müşteri", date, 1000, "Bakım", "", status, paid, null,
            lines.Sum(l => l.Total), Guid.NewGuid(), lines.ToList());

    private static LineDto Part(string name, decimal total) => new(0, "Part", 1, name, 1, total, total);
    private static LineDto Labor(decimal total) => new(0, "Labor", null, "İşçilik", 1, total, total);

    private static DashboardStats Create(params OrderDto[] orders) =>
        DashboardStats.Create(orders, [], [], Today);

    [Fact]
    public void Change_is_null_when_previous_period_is_empty()
    {
        Assert.Null(DashboardStats.Change(500, 0));
        Assert.Equal(50.0, DashboardStats.Change(150, 100));
        Assert.Equal(-25.0, DashboardStats.Change(75, 100));
    }

    [Fact]
    public void Monthly_series_has_twelve_months_and_counts_only_completed_orders()
    {
        var stats = Create(
            Order(1, new DateTime(2026, 11, 10), "Completed", true, Part("Yağ", 300)),
            Order(2, new DateTime(2026, 11, 20), "Open", false, Part("Yağ", 999)),
            Order(3, new DateTime(2026, 12, 1), "Cancelled", false, Part("Yağ", 999)));

        Assert.Equal(DashboardStats.Months, stats.Monthly.Count);
        Assert.Equal(new DateTime(2026, 1, 1), stats.Monthly[0].Month);
        Assert.Equal(300, stats.Monthly.Single(m => m.Month.Month == 11).Amount);
        Assert.Equal(300, stats.YearTotal);
        Assert.Equal(1, stats.OpenCount);
    }

    [Fact]
    public void Year_change_compares_with_previous_twelve_months()
    {
        var stats = Create(
            Order(1, new DateTime(2026, 6, 1), "Completed", true, Labor(150)),
            Order(2, new DateTime(2025, 6, 1), "Completed", true, Labor(100)));

        Assert.Equal(50.0, stats.YearChange);
    }

    [Fact]
    public void Unpaid_total_counts_completed_but_unpaid_orders()
    {
        var stats = Create(
            Order(1, Today, "Completed", false, Labor(200)),
            Order(2, Today, "Completed", true, Labor(500)),
            Order(3, Today, "Open", false, Labor(900)));

        Assert.Equal(200, stats.UnpaidTotal);
        Assert.Equal(1, stats.UnpaidCount);
        Assert.Equal(500m * 100 / 700, stats.CollectionRate.Value, 1);
    }

    [Fact]
    public void Revenue_mix_and_top_parts_are_shares_of_total()
    {
        var stats = Create(
            Order(1, Today, "Completed", true, Part("Yağ", 300), Part("Filtre", 100), Labor(100)),
            Order(2, Today, "Completed", true, Part("Yağ", 300)));

        Assert.Equal(["Parça", "İşçilik"], stats.RevenueMix.Select(x => x.Label));
        Assert.Equal(87.5, stats.RevenueMix[0].Percent, 3);
        Assert.Equal("Yağ", stats.TopParts[0].Label);
        Assert.Equal(600.0 / 700 * 100, stats.TopParts[0].Percent, 3);
    }

    [Fact]
    public void Average_ticket_has_no_change_when_month_has_no_completed_service()
    {
        var stats = Create(Order(1, new DateTime(2026, 11, 5), "Completed", true, Labor(400)));

        Assert.Equal(0, stats.AverageTicket.Value);
        Assert.Null(stats.AverageTicket.Change);
    }

    [Fact]
    public void Low_stock_and_due_maintenance_lists_are_filtered()
    {
        PartDto[] parts =
        [
            new(1, "P1", "Filtre", "adet", 2, 5, 10, true, Guid.NewGuid()),
            new(2, "P2", "Yağ", "litre", 50, 5, 10, true, Guid.NewGuid()),
            new(3, "P3", "Eski", "adet", 0, 5, 10, false, Guid.NewGuid())
        ];
        MaintenanceDto[] plans =
        [
            new(1, 1, "34ABC12", "Yağ bakımı", Today, null, false, true, Guid.NewGuid()),
            new(2, 1, "34ABC12", "Lastik", Today.AddMonths(3), null, false, false, Guid.NewGuid())
        ];

        var stats = DashboardStats.Create([], parts, plans, Today);

        Assert.Equal("Filtre", Assert.Single(stats.LowStock).Label);
        Assert.Equal(40.0, stats.LowStock[0].Percent);
        Assert.StartsWith("Yağ bakımı", Assert.Single(stats.DueMaintenance).Label);
    }
}
