using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

public sealed class VehiclesPage : CrudPage<VehicleDto>
{
    private const int MinModelYear = 1950;

    public VehiclesPage(IApiClient api) : base(api, "Araç sağlık kartları", "vehicles")
    {
        AddCrudActions("Yeni araç");
        Action("Sağlık kartı", Icons.Health, () => VehicleHealthForm.ShowFor(this, Api, Selected()));
        AddExportActions();
    }

    protected override string DeleteQuestion(VehicleDto item) => $"{item.Plate} plakalı araç silinsin mi?";

    protected override async Task<bool> Edit(VehicleDto? x)
    {
        var customers = await Api.Get<List<CustomerDto>>("customers");
        var choices = customers.Where(c => c.Active || c.Id == x?.CustomerId).Select(c => new Choice(c.Id, c.Name));

        using var dialog = new EditDialog(x == null ? "Araç ekle" : "Araç düzenle");
        dialog.Select("customer", "Müşteri", choices, x?.CustomerId)
            .TextField("plate", "Plaka", x?.Plate ?? "", required: true)
            .TextField("brand", "Marka", x?.Brand ?? "", required: true)
            .TextField("model", "Model", x?.Model ?? "", required: true)
            .Number("year", "Model yılı", x?.Year ?? DateTime.Today.Year, min: MinModelYear, max: DateTime.Today.Year + 1)
            .Number("km", "Güncel km", x?.Mileage ?? 0, min: 0, max: 5_000_000)
            .Check("active", "Aktif", x?.Active ?? true);
        dialog.OnSave = () => Api.Save(
            x == null ? Resource : $"{Resource}/{x.Id}",
            new VehicleInput(dialog.I("customer"), dialog.S("plate"), dialog.S("brand"), dialog.S("model"),
                dialog.I("year"), dialog.I("km"), dialog.B("active"), x?.Version ?? Guid.Empty),
            update: x != null);
        return dialog.ShowDialog(this) == DialogResult.OK;
    }
}
