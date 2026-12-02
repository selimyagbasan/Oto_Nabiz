using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Genel bakış paneli: dört sütunlu kart ızgarası.
/// 1. satır: 12 aylık servis tutarı (alan grafiği) + atölyedeki araçlar,
/// 2. satır: son servisler + en çok kullanılan parçalar,
/// 3. satır: kritik stok, bakım zamanı, ödenmemiş tutar, gelir dağılımı,
/// 4. satır: bu ayın performans göstergeleri.
/// </summary>
public sealed class DashboardPage : XtraUserControl, IPage
{
    private static readonly int[] RowHeights = [290, 260, 215, 165];

    private readonly IApiClient api;
    private readonly Func<string, Task>? navigate;

    private readonly DashCard trendCard = new("Servis tutarı", "Son 12 ayda tamamlanan servisler.", headerHeight: 84) { TitleFont = DashTheme.Big };
    private readonly DeltaBadge trendBadge = new();
    private readonly ChartControl trendChart = new() { Dock = DockStyle.Fill };

    private readonly DashCard nowCard = new("0", "araç şu an atölyede", headerHeight: 84) { TitleFont = DashTheme.Big };
    private readonly ShareBarList statusList = new();

    private readonly DashCard recentCard = new("Son servisler", "En son açılan servis kayıtları; çift tıklayınca açılır.", headerHeight: 60);
    private readonly GridControl recentGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView recentView;

    private readonly DashCard partsCard = new("En çok kullanılan parçalar", "Son 12 ayda tutara göre ilk 5 parça.");
    private readonly ShareBarList partsList = new();

    private readonly DashCard stockCard = new("Kritik stok", "Kritik seviyenin altındaki parçalar.");
    private readonly ShareBarList stockList = new() { FillColor = DashTheme.Negative, EmptyText = "Tüm stoklar yeterli" };

    private readonly DashCard dueCard = new("Bakım zamanı gelen", "Tarihi veya kilometresi dolan planlar.");
    private readonly ShareBarList dueList = new() { EmptyText = "Zamanı gelen bakım yok" };

    private readonly DashCard unpaidCard = new("Ödenmemiş tutar", "Tamamlanmış ama ödemesi alınmamış.");
    private readonly LabelControl unpaidValue = new();
    private readonly LabelControl unpaidDetail = new();

    private readonly DashCard mixCard = new("Gelir dağılımı", "Son 12 ay: parça ve işçilik payı.");
    private readonly ShareBarList mixList = new() { FillColor = DashTheme.Accent };

    private readonly DashCard performanceCard = new("Bu ayın performansı", "Geçen aya göre değişim.", headerHeight: 60);
    private readonly MetricBlock monthOrders = new("Servis sayısı", "Bu ay açılan (iptal hariç)");
    private readonly MetricBlock averageTicket = new("Ortalama servis tutarı", "Bu ay tamamlanan servisler");
    private readonly MetricBlock collection = new("Tahsilat oranı", "Son 12 ay, tutar bazında");

    public DashboardPage(IApiClient api, Func<string, Task>? navigate = null)
    {
        this.api = api;
        this.navigate = navigate;
        Dock = DockStyle.Fill;
        Appearance.BackColor = DashTheme.Page;
        Appearance.Options.UseBackColor = true;
        recentView = new GridView(recentGrid);
        recentGrid.MainView = recentView;

        BuildCards();
        var scroller = new BackdropPanel { Dock = DockStyle.Fill, AutoScroll = true };
        scroller.Controls.Add(BuildGrid());
        scroller.Controls.Add(BuildHeader());
        Controls.Add(scroller);
    }

    public string Caption => "Genel bakış";

    public async Task LoadAsync()
    {
        var ordersTask = api.Get<List<OrderDto>>("orders");
        var partsTask = api.Get<List<PartDto>>("parts");
        var plansTask = api.Get<List<MaintenanceDto>>("maintenance");
        await Task.WhenAll(ordersTask, partsTask, plansTask);
        if (IsDisposed) return;
        Show(DashboardStats.Create(ordersTask.Result, partsTask.Result, plansTask.Result, DateTime.Today));
    }

    // ---------- Yerleşim ----------

    private Control BuildHeader()
    {
        var header = new BackdropPanel { Dock = DockStyle.Top, Height = 64 };
        var title = new LabelControl
        {
            Text = "Servisin bugünkü nabzı",
            Location = new Point(10, 6),
            Appearance = { Font = new Font("Segoe UI Semibold", 17f), ForeColor = DashTheme.Text }
        };
        var date = new LabelControl
        {
            Text = DateTime.Today.ToString("d MMMM yyyy, dddd"),
            Location = new Point(12, 40),
            Appearance = { Font = DashTheme.Small, ForeColor = DashTheme.Muted }
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 300, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 14, 8, 0), BackColor = Color.Transparent };
        buttons.Controls.Add(Ui.Button("Yeni servis", Icons.Add, NewOrder));
        buttons.Controls.Add(Ui.Button("Yenile", Icons.Refresh, LoadAsync));
        header.Controls.Add(buttons);
        header.Controls.Add(title);
        header.Controls.Add(date);
        return header;
    }

    private TableLayoutPanel BuildGrid()
    {
        var grid = new BackdropTable
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = RowHeights.Length,
            Height = RowHeights.Sum() + 8,
            Padding = new Padding(2, 0, 2, 8)
        };
        for (var i = 0; i < 4; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        foreach (var h in RowHeights) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

        Place(grid, trendCard, 0, 0, 3);
        Place(grid, nowCard, 3, 0, 1);
        Place(grid, recentCard, 0, 1, 2);
        Place(grid, partsCard, 2, 1, 2);
        Place(grid, stockCard, 0, 2, 1);
        Place(grid, dueCard, 1, 2, 1);
        Place(grid, unpaidCard, 2, 2, 1);
        Place(grid, mixCard, 3, 2, 1);
        Place(grid, performanceCard, 0, 3, 4);
        return grid;
    }

    private static void Place(TableLayoutPanel grid, DashCard card, int column, int row, int span)
    {
        card.Dock = DockStyle.Fill;
        grid.Controls.Add(card, column, row);
        grid.SetColumnSpan(card, span);
    }

    private void BuildCards()
    {
        trendCard.Body.Controls.Add(trendChart);
        trendCard.SetBadge(trendBadge);
        ChartBuilder.StyleArea(trendChart);

        nowCard.Body.Controls.Add(statusList);
        partsCard.Body.Controls.Add(partsList);
        stockCard.Body.Controls.Add(stockList);
        dueCard.Body.Controls.Add(dueList);
        mixCard.Body.Controls.Add(mixList);

        recentCard.Body.Controls.Add(recentGrid);
        ConfigureRecentGrid();
        recentView.DoubleClick += async (_, _) => await Ui.Run(OpenSelected);

        BuildUnpaidCard();
        var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent };
        for (var i = 0; i < 3; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        metrics.Controls.Add(monthOrders, 0, 0);
        metrics.Controls.Add(averageTicket, 1, 0);
        metrics.Controls.Add(collection, 2, 0);
        performanceCard.Body.Controls.Add(metrics);

        AddLink(stockCard, "Parça ve stok →", "Parts");
        AddLink(dueCard, "Bakım planları →", "Maintenance");
        AddLink(unpaidCard, "Servis kayıtları →", "Orders");
        AddLink(recentCard, "Tüm servisler →", "Orders");
    }

    private void BuildUnpaidCard()
    {
        unpaidValue.Location = new Point(14, 4);
        unpaidValue.Appearance.Font = DashTheme.Big;
        unpaidValue.Appearance.ForeColor = DashTheme.Text;
        unpaidDetail.Location = new Point(16, 50);
        unpaidDetail.Appearance.Font = DashTheme.Small;
        unpaidDetail.Appearance.ForeColor = DashTheme.Muted;
        unpaidCard.Body.Controls.Add(unpaidValue);
        unpaidCard.Body.Controls.Add(unpaidDetail);
    }

    /// <summary>Kartın altına ilgili ekranı açan bağlantı ekler (template'teki "View all" karşılığı).</summary>
    private void AddLink(DashCard card, string text, string pageKey)
    {
        if (navigate == null) return;
        var link = new HyperlinkLabelControl
        {
            Text = text,
            Dock = DockStyle.Bottom,
            Padding = new Padding(16, 4, 0, 4),
            Cursor = Cursors.Hand
        };
        link.Appearance.ForeColor = DashTheme.Brand;
        link.Appearance.Font = DashTheme.Small;
        link.HyperlinkClick += async (_, _) => await Ui.Run(() => navigate(pageKey));
        card.Body.Controls.Add(link);
    }

    private void ConfigureRecentGrid()
    {
        recentGrid.LookAndFeel.UseDefaultLookAndFeel = true;
        var o = recentView.OptionsView;
        o.ShowGroupPanel = false;
        o.ShowIndicator = false;
        o.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        o.ShowColumnHeaders = true;
        o.ColumnAutoWidth = true;
        recentView.OptionsBehavior.Editable = false;
        recentView.OptionsSelection.EnableAppearanceFocusedCell = false;
        recentView.FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.None;
        recentView.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        recentView.RowHeight = 32;
        recentView.Appearance.HeaderPanel.ForeColor = DashTheme.Muted;
        recentView.Appearance.HeaderPanel.Font = DashTheme.Small;
        recentView.Appearance.Row.Font = DashTheme.Body;
        GridStyle.ApplyGlassColors(recentView);
        recentView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName != nameof(RecentRow.Status)) return;
            e.Appearance.ForeColor = (e.CellValue as string) switch
            {
                "Atölyede" => DashTheme.Accent,
                "Ödeme bekliyor" => DashTheme.Negative,
                "Ödendi" => DashTheme.Positive,
                _ => DashTheme.Muted
            };
        };
    }

    // ---------- Veri ----------

    /// <summary>Son servisler tablosunun satırı.</summary>
    private sealed record RecentRow(int Id, string Plate, string Complaint, DateTime Date, string Status, decimal Total);

    private void Show(DashboardStats s)
    {
        ChartBuilder.FillArea(trendChart, s.Monthly);
        trendCard.SetText($"{s.YearTotal:N0} TL", "Son 12 ayda tamamlanan servislerin toplamı.");
        trendBadge.SetValue(s.YearChange, "önceki 12 aya göre");
        trendCard.SetBadge(trendBadge);

        nowCard.SetText(s.OpenCount.ToString(), "araç şu an atölyede");
        statusList.SetItems(s.StatusShare);
        partsList.SetItems(s.TopParts);
        stockList.SetItems(s.LowStock);
        dueList.SetItems(s.DueMaintenance);
        mixList.SetItems(s.RevenueMix);

        unpaidValue.Text = $"{s.UnpaidTotal:N2} TL";
        unpaidDetail.Text = s.UnpaidCount == 0 ? "Bekleyen ödeme yok" : $"{s.UnpaidCount} serviste ödeme bekleniyor";

        recentGrid.DataSource = s.Recent.Select(o => new RecentRow(o.Id, o.Plate, o.Complaint, o.Date, StatusOf(o), o.Total)).ToList();
        SetRecentColumns();

        monthOrders.SetValue(s.MonthOrders.Value.ToString("N0"), s.MonthOrders.Change, "geçen aya göre");
        var hasAverage = s.AverageTicket.Value > 0;
        averageTicket.SetValue(hasAverage ? $"{s.AverageTicket.Value:N0} TL" : "–", s.AverageTicket.Change, "geçen aya göre", showBadge: hasAverage);
        collection.SetValue($"%{s.CollectionRate.Value:0.#}", null, "", showBadge: false);
    }

    private static string StatusOf(OrderDto o) => o.Status switch
    {
        "Open" => "Atölyede",
        "Cancelled" => "İptal",
        _ => o.Paid ? "Ödendi" : "Ödeme bekliyor"
    };

    private void SetRecentColumns()
    {
        if (recentView.Columns.Count == 0) recentView.PopulateColumns();
        var captions = new Dictionary<string, string>
        {
            [nameof(RecentRow.Id)] = "No",
            [nameof(RecentRow.Plate)] = "Plaka",
            [nameof(RecentRow.Complaint)] = "Şikâyet",
            [nameof(RecentRow.Date)] = "Tarih",
            [nameof(RecentRow.Status)] = "Durum",
            [nameof(RecentRow.Total)] = "Tutar (TL)"
        };
        foreach (DevExpress.XtraGrid.Columns.GridColumn c in recentView.Columns) c.Caption = captions[c.FieldName];
        var date = recentView.Columns[nameof(RecentRow.Date)];
        date.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        date.DisplayFormat.FormatString = "dd.MM.yyyy";
        var total = recentView.Columns[nameof(RecentRow.Total)];
        total.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        total.DisplayFormat.FormatString = "n2";
        recentView.Columns[nameof(RecentRow.Id)].Visible = false;
        recentView.Columns[nameof(RecentRow.Plate)].MinWidth = 108;
        recentView.Columns[nameof(RecentRow.Date)].MinWidth = 94;
        recentView.Columns[nameof(RecentRow.Status)].MinWidth = 128;
        recentView.Columns[nameof(RecentRow.Total)].MinWidth = 92;
        recentView.Columns[nameof(RecentRow.Complaint)].Width = 200;
    }

    // ---------- Eylemler ----------

    private Task OpenSelected()
    {
        if (recentView.GetFocusedRow() is not RecentRow row) return Task.CompletedTask;
        OrderForm.ShowFor(this, api, row.Id);
        return LoadAsync();
    }

    private async Task NewOrder()
    {
        var id = await OrderEditor.Show(this, api, null);
        if (id.HasValue) OrderForm.ShowFor(this, api, id.Value);
        await LoadAsync();
    }
}
