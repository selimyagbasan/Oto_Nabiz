using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Raporlar: tarih aralığına göre servis/tahsilat toplamları, aylık grafik, parça dağılımı ve dışa aktarma.
/// Genel bakışla aynı cam kart düzenini kullanır.
/// </summary>
public sealed class ReportsPage : XtraUserControl, IPage
{
    private const int DefaultMonths = 6;
    private static readonly int[] RowHeights = [100, 225];

    private readonly IApiClient api;
    private readonly DateEdit from = new() { Width = 140 };
    private readonly DateEdit to = new() { Width = 140, DateTime = DateTime.Today };
    private readonly DashCard serviceCard = new("0 TL", "Servis tutarı — servis tarihine göre", separator: false, headerHeight: 80) { TitleFont = DashTheme.Big };
    private readonly DashCard collectedCard = new("0 TL", "Tahsilat — ödeme tarihine göre", separator: false, headerHeight: 80) { TitleFont = DashTheme.Big };
    private readonly DashCard monthlyCard = new("Aylık servis tutarı", "Seçili aralıkta tamamlanan servisler (TL).");
    private readonly DashCard shareCard = new("Parça tutarı dağılımı", "Kullanılan parçaların tutar payı.");
    private readonly DashCard partsCard = new("Kullanılan parçalar", "PDF, Excel veya baskı önizleme ile dışa aktarılabilir.", headerHeight: 60);
    private readonly ChartControl monthly = new() { Dock = DockStyle.Fill };
    private readonly ChartControl share = new() { Dock = DockStyle.Fill };
    private readonly TablePage<PartUsage> parts;
    private ReportDto? last;

    public ReportsPage(IApiClient api)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        from.DateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1 - DefaultMonths);
        parts = new TablePage<PartUsage>("Kullanılan parçalar", () => Task.FromResult(last?.Parts ?? []));
        parts.Action("PDF'e aktar", Icons.Pdf, ExportPdf);
        parts.Action("Excel'e aktar", Icons.Excel, ExportExcel);
        parts.Action("Baskı önizleme", Icons.Print, () => { parts.Grid.ShowRibbonPrintPreview(); return Task.CompletedTask; });
        parts.HideTitle();

        ChartBuilder.StyleGlass(monthly);
        ChartBuilder.StyleGlass(share);
        monthly.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        share.Legend.BackColor = Glass.CardColor;
        monthlyCard.Body.Controls.Add(monthly);
        shareCard.Body.Controls.Add(share);
        partsCard.Body.Controls.Add(parts);

        var root = new BackdropPanel { Dock = DockStyle.Fill };
        root.Controls.Add(partsCard);
        root.Controls.Add(BuildGrid());
        root.Controls.Add(CreateFilterBar());
        root.Controls.Add(CreateHeader());
        partsCard.Dock = DockStyle.Fill;
        Controls.Add(root);
    }

    public string Caption => "Raporlar";

    private static Control CreateHeader() => new LabelControl
    {
        Text = "Raporlar",
        AutoSizeMode = LabelAutoSizeMode.None,
        Dock = DockStyle.Top,
        Height = 48,
        Padding = new Padding(10, 6, 0, 0),
        Appearance = { Font = new Font("Segoe UI Semibold", 17f), ForeColor = DashTheme.Text }
    };

    private FlowLayoutPanel CreateFilterBar()
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6, 4, 6, 4), BackColor = Color.Transparent };
        bar.Controls.Add(new LabelControl { Text = "Başlangıç", Padding = new Padding(4, 8, 4, 0) });
        bar.Controls.Add(from);
        bar.Controls.Add(new LabelControl { Text = "Bitiş", Padding = new Padding(12, 8, 4, 0) });
        bar.Controls.Add(to);
        bar.Controls.Add(Ui.Button("Raporu getir", Icons.Refresh, LoadAsync));
        return bar;
    }

    private BackdropTable BuildGrid()
    {
        var grid = new BackdropTable { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 2, Height = RowHeights.Sum() };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        foreach (var h in RowHeights) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        foreach (var (card, column, row) in new[] { (serviceCard, 0, 0), (collectedCard, 1, 0), (monthlyCard, 0, 1), (shareCard, 1, 1) })
        {
            card.Dock = DockStyle.Fill;
            grid.Controls.Add(card, column, row);
        }
        return grid;
    }

    public async Task LoadAsync()
    {
        if (from.DateTime.Date > to.DateTime.Date) throw new InvalidOperationException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        last = await api.Get<ReportDto>($"reports?from={from.DateTime:yyyy-MM-dd}&to={to.DateTime:yyyy-MM-dd}");
        serviceCard.SetText($"{last.ServiceTotal:N2} TL", "Servis tutarı — servis tarihine göre");
        collectedCard.SetText($"{last.CollectedTotal:N2} TL", "Tahsilat — ödeme tarihine göre");
        ChartBuilder.FillMonthly(monthly, last.Monthly);
        ChartBuilder.FillShare(share, last.Parts);
        await parts.Reload();
    }

    private Task ExportPdf() => Export("PDF|*.pdf", "pdf", path => parts.Grid.ExportToPdf(path));

    private Task ExportExcel() => Export("Excel|*.xlsx", "xlsx", path => parts.Grid.ExportToXlsx(path));

    private Task Export(string filter, string extension, Action<string> write)
    {
        using var dialog = new SaveFileDialog { Filter = filter, FileName = $"OtoNabiz-parca-raporu.{extension}" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            write(dialog.FileName);
            Ui.Notify("Rapor dışa aktarıldı.");
        }
        return Task.CompletedTask;
    }
}
