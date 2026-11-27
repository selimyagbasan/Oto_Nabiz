using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Parça kartları ve stok işlemleri. Kart düzenleme ve stok düzeltme yalnız yöneticiye açıktır.</summary>
public sealed class PartsPage : CrudPage<PartDto>
{
    public PartsPage(IApiClient api) : base(api, "Parça envanteri", "parts")
    {
        if (api.Admin)
        {
            AddCrudActions("Yeni parça");
            Action("Stok düzelt", Icons.StockFix, () => ChangeStock(correction: true));
        }
        Action("Stok girişi", Icons.StockIn, () => ChangeStock(correction: false));
        Action("Hareketler", Icons.History, ShowMovements);
        AddExportActions();
    }

    protected override string DeleteQuestion(PartDto item) => $"{item.Name} parça kartı silinsin mi?";

    protected override Task<bool> Edit(PartDto? x)
    {
        using var dialog = new EditDialog(x == null ? "Parça kartı ekle" : "Parça kartı düzenle");
        dialog.TextField("code", "Parça kodu", x?.Code ?? "", required: true)
            .TextField("name", "Parça adı", x?.Name ?? "", required: true)
            .Select("unit", "Birim", [new(1, "adet"), new(2, "litre")], x?.Unit == "litre" ? 2 : 1)
            .Number("min", "Kritik stok", x?.MinStock ?? 0, min: 0)
            .Number("price", "Satış fiyatı (TL)", x?.SalePrice ?? 0, min: 0)
            .Check("active", "Aktif", x?.Active ?? true);
        dialog.OnSave = () => Api.Save(
            x == null ? Resource : $"{Resource}/{x.Id}",
            new PartInput(dialog.S("code"), dialog.S("name"), dialog.I("unit") == 1 ? "adet" : "litre",
                dialog.N("min"), dialog.N("price"), dialog.B("active"), x?.Version ?? Guid.Empty),
            update: x != null);
        return Task.FromResult(dialog.ShowDialog(this) == DialogResult.OK);
    }

    /// <summary>Stok girişi (+) veya düzeltme (+/-). Aynı istek kimliği sayesinde tekrar gönderim stok bozmaz.</summary>
    private async Task ChangeStock(bool correction)
    {
        var part = Selected();
        using var dialog = new EditDialog(correction ? "Stok düzeltme (+ / -)" : "Stok girişi");
        dialog.TextField("part", "Parça", $"{part.Name} • Mevcut {part.Stock:#,0.###} {part.Unit}")
            .Number("quantity", "Miktar", 1, min: correction ? -1_000_000 : 0)
            .TextField("note", "İşlem açıklaması", required: true);
        dialog.ReadOnly("part");
        var requestId = Guid.NewGuid();
        var route = $"{Resource}/{part.Id}/{(correction ? "corrections" : "receipts")}";
        dialog.OnSave = () => Api.Save(route, new StockInput(requestId, dialog.N("quantity"), dialog.S("note"), part.Version));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Ui.Notify("Stok hareketi kaydedildi.");
        await Reload();
    }

    private async Task ShowMovements()
    {
        var part = Selected();
        using var form = new DevExpress.XtraEditors.XtraForm
        {
            Text = $"{part.Name} | Stok hareketleri",
            Width = 1050,
            Height = 650,
            StartPosition = FormStartPosition.CenterParent
        };
        var table = new TablePage<StockDto>("Stok hareketleri", () => Api.Get<List<StockDto>>($"{Resource}/{part.Id}/movements"));
        form.Controls.Add(table);
        await table.Reload();
        form.ShowDialog(this);
    }
}
