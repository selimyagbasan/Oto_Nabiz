using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

public sealed class MaintenancePage : CrudPage<MaintenanceDto>
{
    public MaintenancePage(IApiClient api) : base(api, "Bakım planları", "maintenance")
    {
        AddCrudActions("Yeni plan");
        AddExportActions();
    }

    protected override string DeleteQuestion(MaintenanceDto item) => $"\"{item.Title}\" bakım planı silinsin mi?";

    protected override async Task<bool> Edit(MaintenanceDto? x)
    {
        var cars = await Api.Get<List<VehicleDto>>("vehicles");
        var choices = cars.Where(v => v.Active || v.Id == x?.VehicleId).Select(v => new Choice(v.Id, v.Plate));

        using var dialog = new EditDialog(x == null ? "Yeni bakım planı" : "Bakım planı");
        dialog.Select("car", "Araç", choices, x?.VehicleId)
            .TextField("title", "Bakım başlığı", x?.Title ?? "", required: true)
            .Date("date", "Sonraki bakım tarihi", x?.DueDate)
            .Number("km", "Sonraki bakım km", x?.DueMileage ?? 0, nullable: true, min: 0, max: 5_000_000)
            .Check("done", "Yapıldı", x?.Done ?? false);
        dialog.OnSave = () => Api.Save(
            x == null ? Resource : $"{Resource}/{x.Id}",
            new MaintenanceInput(dialog.I("car"), dialog.S("title"), dialog.D("date"), dialog.NI("km"), dialog.B("done"), x?.Version ?? Guid.Empty),
            update: x != null);
        return dialog.ShowDialog(this) == DialogResult.OK;
    }
}
