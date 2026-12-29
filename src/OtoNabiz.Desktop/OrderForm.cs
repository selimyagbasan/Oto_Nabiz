using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Servis detayı: parça/işçilik satırları, tamamlama, iptal, ödeme ve yazdırılabilir servis özeti.</summary>
public sealed class OrderForm : XtraForm
{
    private readonly IApiClient api;
    private readonly int id;
    private readonly TablePage<LineDto> table;
    private readonly LabelControl summary = Ui.Title("");
    private OrderDto? order;

    private OrderForm(IApiClient api, int id)
    {
        this.api = api;
        this.id = id;
        Text = $"Servis #{id}";
        Width = 1280;
        Height = 720;
        StartPosition = FormStartPosition.CenterParent;

        table = new TablePage<LineDto>("Parça ve işçilik", LoadLines);
        table.Action("Parça ekle", Icons.Part, () => EditLine(null, isPart: true));
        table.Action("İşçilik ekle", Icons.Add, () => EditLine(null, isPart: false));
        table.Action("Satır düzenle", Icons.Edit, () => { var x = table.Selected(); return EditLine(x, x.Kind == "Part"); });
        table.Action("Satır sil", Icons.Delete, DeleteLine);
        table.Action("Servisi tamamla", Icons.Complete, Complete);
        table.Action("İptal et", Icons.Cancel, Cancel);
        table.Action("Ödeme değiştir", Icons.Payment, TogglePayment);
        table.Action("Servis özeti", Icons.Preview, () => { ShowSummaryReport(); return Task.CompletedTask; });

        Controls.Add(table);
        Controls.Add(summary);
        Shown += async (_, _) => await Ui.Run(table.Reload);
    }

    public static void ShowFor(IWin32Window owner, IApiClient api, int id)
    {
        using var form = new OrderForm(api, id);
        form.ShowDialog(owner);
    }

    private OrderDto Current => order ?? throw new InvalidOperationException("Servis henüz yüklenmedi.");

    private async Task<List<LineDto>> LoadLines()
    {
        order = await api.Get<OrderDto>($"orders/{id}");
        summary.Text = $"{order.Plate} • {order.Customer} • {order.Total:N2} TL • {(order.Paid ? "Ödendi" : "Ödenmedi")} • {Ui.StatusText(order.Status)}";
        return order.Lines;
    }

    private async Task EditLine(LineDto? x, bool isPart)
    {
        var o = Current;
        if (o.Status != "Open") throw new InvalidOperationException("Tamamlanmış veya iptal edilmiş servis düzenlenemez.");

        using var dialog = new EditDialog(isPart ? "Kullanılan parça" : "İşçilik");
        List<PartDto> parts = [];
        if (isPart)
        {
            parts = await api.Get<List<PartDto>>("parts");
            var choices = parts.Where(p => p.Active || p.Id == x?.PartId)
                .Select(p => new Choice(p.Id, $"{p.Name} • {p.SalePrice:N2} TL/{p.Unit} • stok {p.Stock:#,0.###}"));
            dialog.Select("part", "Parça", choices, x?.PartId);
        }
        dialog.TextField("description", "Açıklama", x?.Description ?? "", required: !isPart)
            .Number("quantity", isPart ? "Miktar" : "İşçilik adedi / saat", x?.Quantity ?? 1, min: 0);
        if (!isPart) dialog.Number("price", "Birim ücret (TL)", x?.UnitPrice ?? 0, min: 0);

        dialog.OnSave = () =>
        {
            var description = dialog.S("description");
            if (isPart && description.Length == 0) description = parts.FirstOrDefault(p => p.Id == dialog.I("part"))?.Name ?? "";
            var input = new LineInput(isPart ? "Part" : "Labor", isPart ? dialog.I("part") : null, description,
                dialog.N("quantity"), isPart ? 0 : dialog.N("price"), o.Version);
            return api.Save(x == null ? $"orders/{id}/lines" : $"orders/{id}/lines/{x.Id}", input, update: x != null);
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) await table.Reload();
    }

    private async Task DeleteLine()
    {
        var line = table.Selected();
        if (!Ui.Confirm($"\"{line.Description}\" satırı silinsin mi?")) return;
        await api.Delete($"orders/{id}/lines/{line.Id}", Current.Version);
        await table.Reload();
    }

    private async Task Complete()
    {
        if (!Ui.Confirm("Servis tamamlanacak ve parçalar stoktan düşülecek. Devam edilsin mi?")) return;
        await api.Save($"orders/{id}/complete", new VersionRequest(Current.Version));
        Ui.Notify("Servis tamamlandı, stok güncellendi.");
        await table.Reload();
    }

    private async Task Cancel()
    {
        if (!Ui.Confirm("Açık servis iptal edilsin mi?")) return;
        await api.Save($"orders/{id}/cancel", new VersionRequest(Current.Version));
        await table.Reload();
    }

    private async Task TogglePayment()
    {
        var o = Current;
        if (!Ui.Confirm(o.Paid ? "Ödendi bilgisi kaldırılsın mı?" : "Servis ücreti tamamen tahsil edildi mi?")) return;
        await api.Save($"orders/{id}/payment", new PaymentInput(!o.Paid, o.Version), update: true);
        Ui.Notify("Ödeme durumu güncellendi.");
        await table.Reload();
    }

    /// <summary>DevExpress XtraReports ile servis özetini önizler; buradan yazdırılabilir veya PDF'e aktarılabilir.</summary>
    private void ShowSummaryReport()
    {
        using var report = new ServiceSummaryReport(Current);
        using var tool = new ReportPrintTool(report);
        tool.ShowRibbonPreviewDialog();
    }
}
