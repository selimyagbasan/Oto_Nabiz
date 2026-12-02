using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Bir ayın toplam servis tutarı.</summary>
public sealed record MonthAmount(DateTime Month, decimal Amount);

/// <summary>Pay çubuğu satırı: etiket, gösterilecek değer metni ve 0–100 arası doluluk.</summary>
public sealed record ShareItem(string Label, string ValueText, double Percent);

/// <summary>Önceki döneme göre değişimi olan gösterge. <see cref="Change"/> yüzde; önceki dönem boşsa null.</summary>
public sealed record Metric(decimal Value, double? Change);

/// <summary>
/// Genel bakış panelinin tüm hesapları. Arayüzden bağımsızdır (yalnız DTO alır),
/// bu yüzden birim testleriyle doğrulanabilir.
/// </summary>
public sealed record DashboardStats(
    IReadOnlyList<MonthAmount> Monthly,
    decimal YearTotal,
    double? YearChange,
    int OpenCount,
    IReadOnlyList<ShareItem> StatusShare,
    IReadOnlyList<OrderDto> Recent,
    IReadOnlyList<ShareItem> TopParts,
    IReadOnlyList<ShareItem> LowStock,
    IReadOnlyList<ShareItem> DueMaintenance,
    decimal UnpaidTotal,
    int UnpaidCount,
    IReadOnlyList<ShareItem> RevenueMix,
    Metric MonthOrders,
    Metric AverageTicket,
    Metric CollectionRate)
{
    public const int Months = 12;
    public const int RecentCount = 6;
    public const int TopPartCount = 5;
    public const int ListCount = 4;

    private const string Open = "Open";
    private const string Completed = "Completed";
    private const string Cancelled = "Cancelled";

    public static DashboardStats Create(
        IReadOnlyCollection<OrderDto> orders,
        IReadOnlyCollection<PartDto> parts,
        IReadOnlyCollection<MaintenanceDto> maintenance,
        DateTime today)
    {
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var yearStart = thisMonth.AddMonths(1 - Months);
        var priorStart = yearStart.AddMonths(-Months);
        var billable = orders.Where(o => o.Status == Completed).ToList();
        var lastYear = billable.Where(o => o.Date >= yearStart).ToList();
        var priorYear = billable.Where(o => o.Date >= priorStart && o.Date < yearStart).ToList();
        var unpaid = billable.Where(o => !o.Paid).ToList();

        return new DashboardStats(
            Monthly: MonthlyTotals(billable, yearStart),
            YearTotal: lastYear.Sum(o => o.Total),
            YearChange: Change(lastYear.Sum(o => o.Total), priorYear.Sum(o => o.Total)),
            OpenCount: orders.Count(o => o.Status == Open),
            StatusShare: StatusShares(orders.Where(o => o.Date >= yearStart).ToList()),
            Recent: orders.OrderByDescending(o => o.Date).ThenByDescending(o => o.Id).Take(RecentCount).ToList(),
            TopParts: TopPartShares(lastYear),
            LowStock: LowStockItems(parts),
            DueMaintenance: DueItems(maintenance),
            UnpaidTotal: unpaid.Sum(o => o.Total),
            UnpaidCount: unpaid.Count,
            RevenueMix: RevenueShares(lastYear),
            MonthOrders: MonthCount(orders, thisMonth),
            AverageTicket: MonthAverage(billable, thisMonth),
            CollectionRate: new Metric(Rate(lastYear), null));
    }

    /// <summary>Yüzde değişim; önceki değer sıfırsa karşılaştırma anlamsız olduğu için null.</summary>
    public static double? Change(decimal current, decimal previous) =>
        previous == 0 ? null : (double)Math.Round((current - previous) / previous * 100, 1);

    private static List<MonthAmount> MonthlyTotals(List<OrderDto> billable, DateTime start) =>
        Enumerable.Range(0, Months)
            .Select(i => start.AddMonths(i))
            .Select(m => new MonthAmount(m, billable.Where(o => o.Date >= m && o.Date < m.AddMonths(1)).Sum(o => o.Total)))
            .ToList();

    private static List<ShareItem> StatusShares(List<OrderDto> orders)
    {
        var groups = new (string Label, int Count)[]
        {
            ("Atölyede (açık)", orders.Count(o => o.Status == Open)),
            ("Tamamlandı, ödendi", orders.Count(o => o.Status == Completed && o.Paid)),
            ("Ödeme bekliyor", orders.Count(o => o.Status == Completed && !o.Paid)),
            ("İptal", orders.Count(o => o.Status == Cancelled))
        };
        var total = Math.Max(1, orders.Count);
        return groups.Where(g => g.Count > 0)
            .Select(g => new ShareItem(g.Label, $"{g.Count} · %{Math.Round(100.0 * g.Count / total)}", 100.0 * g.Count / total))
            .ToList();
    }

    private static List<ShareItem> TopPartShares(List<OrderDto> orders)
    {
        var parts = orders.SelectMany(o => o.Lines).Where(l => l.Kind == "Part")
            .GroupBy(l => l.Description)
            .Select(g => (Name: g.Key, Total: g.Sum(l => l.Total), Count: g.Count()))
            .OrderByDescending(x => x.Total)
            .ToList();
        var sum = parts.Sum(x => x.Total);
        if (sum == 0) return [];
        return parts.Take(TopPartCount)
            .Select(x => new ShareItem(x.Name, $"{x.Total:N0} TL · {x.Count} kez", (double)(x.Total / sum * 100)))
            .ToList();
    }

    private static List<ShareItem> LowStockItems(IEnumerable<PartDto> parts) =>
        parts.Where(p => p.Active && p.Stock <= p.MinStock)
            .OrderBy(p => p.MinStock == 0 ? 1 : p.Stock / p.MinStock)
            .Take(ListCount)
            .Select(p => new ShareItem(p.Name, $"{p.Stock:#,0.###} / {p.MinStock:#,0.###} {p.Unit}",
                p.MinStock == 0 ? 100 : Math.Min(100, (double)(p.Stock / p.MinStock * 100))))
            .ToList();

    private static List<ShareItem> DueItems(IEnumerable<MaintenanceDto> plans) =>
        plans.Where(p => !p.Done && p.Due)
            .OrderBy(p => p.DueDate ?? DateTime.MaxValue)
            .Take(ListCount)
            .Select(p => new ShareItem($"{p.Title} · {p.Plate}", DueText(p), 0))
            .ToList();

    private static string DueText(MaintenanceDto p) =>
        p.DueDate is { } date ? date.ToString("dd.MM.yyyy") : p.DueMileage is { } km ? $"{km:N0} km" : "-";

    private static List<ShareItem> RevenueShares(List<OrderDto> orders)
    {
        var lines = orders.SelectMany(o => o.Lines).ToList();
        var part = lines.Where(l => l.Kind == "Part").Sum(l => l.Total);
        var labor = lines.Where(l => l.Kind == "Labor").Sum(l => l.Total);
        var sum = part + labor;
        if (sum == 0) return [];
        return
        [
            new ShareItem("Parça", $"{part:N0} TL · %{Math.Round(part / sum * 100)}", (double)(part / sum * 100)),
            new ShareItem("İşçilik", $"{labor:N0} TL · %{Math.Round(labor / sum * 100)}", (double)(labor / sum * 100))
        ];
    }

    private static Metric MonthCount(IEnumerable<OrderDto> orders, DateTime month)
    {
        var active = orders.Where(o => o.Status != Cancelled).ToList();
        decimal Count(DateTime m) => active.Count(o => o.Date >= m && o.Date < m.AddMonths(1));
        return new Metric(Count(month), Change(Count(month), Count(month.AddMonths(-1))));
    }

    private static Metric MonthAverage(List<OrderDto> billable, DateTime month)
    {
        decimal Average(DateTime m)
        {
            var list = billable.Where(o => o.Date >= m && o.Date < m.AddMonths(1)).ToList();
            return list.Count == 0 ? 0 : list.Average(o => o.Total);
        }
        var current = Average(month);
        // Bu ay henüz tamamlanan servis yoksa "-%100" göstermek yanıltıcı olur: karşılaştırma yapılmaz.
        return current == 0 ? new Metric(0, null) : new Metric(current, Change(current, Average(month.AddMonths(-1))));
    }

    private static decimal Rate(List<OrderDto> billable)
    {
        var total = billable.Sum(o => o.Total);
        return total == 0 ? 0 : Math.Round(billable.Where(o => o.Paid).Sum(o => o.Total) / total * 100, 1);
    }
}
