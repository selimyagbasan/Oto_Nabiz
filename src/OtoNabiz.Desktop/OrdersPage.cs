using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Servis kayıtları listesi. Servis silinmez; açık servis iptal edilir.</summary>
public sealed class OrdersPage : CrudPage<OrderDto>
{
    public OrdersPage(IApiClient api) : base(api, "Servis kayıtları", "orders")
    {
        Action("Yeni servis", Icons.Add, CreateAndOpen);
        Action("Servisi aç", Icons.Open, OpenSelected);
        Action("Bilgileri düzenle", Icons.Edit, () => EditAndReload(Selected()));
        OnRowDoubleClick(OpenSelected);
        AddExportActions();
    }

    private async Task CreateAndOpen()
    {
        var id = await OrderEditor.Show(this, Api, null);
        if (id.HasValue) OrderForm.ShowFor(this, Api, id.Value);
        await Reload();
    }

    private async Task OpenSelected()
    {
        OrderForm.ShowFor(this, Api, Selected().Id);
        await Reload();
    }

    protected override async Task<bool> Edit(OrderDto? item) => await OrderEditor.Show(this, Api, item) != null;
}

/// <summary>Servis kabul / servis bilgileri formu; hem liste hem de genel bakış ekranından kullanılır.</summary>
public static class OrderEditor
{
    public static async Task<int?> Show(IWin32Window owner, IApiClient api, OrderDto? x)
    {
        var cars = await api.Get<List<VehicleDto>>("vehicles");
        var choices = cars.Where(v => v.Active || v.Id == x?.VehicleId).Select(v => new Choice(v.Id, $"{v.Plate} • {v.Brand} {v.Model}"));

        using var dialog = new EditDialog(x == null ? "Servis kabul" : "Servis bilgileri");
        dialog.Select("car", "Araç", choices, x?.VehicleId)
            .Date("date", "Kabul tarihi", x?.Date ?? DateTime.Today, required: true)
            .Number("km", "Kabul km", x?.Mileage ?? 0, min: 0, max: 5_000_000)
            .TextField("complaint", "Şikâyet", x?.Complaint ?? "", multiline: true, required: true)
            .TextField("findings", "Yapılan işlemler", x?.Findings ?? "", multiline: true);
        if (x != null) dialog.ReadOnly("car");

        int? id = null;
        dialog.OnSave = async () => id = await api.Save(
            x == null ? "orders" : $"orders/{x.Id}",
            new OrderInput(dialog.I("car"), dialog.D("date") ?? DateTime.Today, dialog.I("km"),
                dialog.S("complaint"), dialog.S("findings"), x?.Version ?? Guid.Empty),
            update: x != null);
        return dialog.ShowDialog(owner) == DialogResult.OK ? id : null;
    }
}
