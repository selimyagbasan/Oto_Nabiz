using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Aracın sağlık kartı: özet göstergeler, servis geçmişi ve bakım planları sekmeleri.</summary>
public sealed class VehicleHealthForm : XtraForm
{
    private readonly IApiClient api;
    private readonly VehicleDto vehicle;
    private readonly StatCard serviceCount = new("Servis sayısı", Icons.Order);
    private readonly StatCard spent = new("Toplam harcama", Icons.Cash);
    private readonly StatCard lastService = new("Son servis", Icons.Calendar);
    private readonly StatCard due = new("Zamanı gelen bakım", Icons.Bell);
    private readonly TablePage<OrderDto> history;
    private readonly TablePage<MaintenanceDto> plans;

    private VehicleHealthForm(IApiClient api, VehicleDto vehicle)
    {
        this.api = api;
        this.vehicle = vehicle;
        Text = $"{vehicle.Plate} | Araç sağlık kartı";
        Width = 1150;
        Height = 760;
        StartPosition = FormStartPosition.CenterParent;

        history = new TablePage<OrderDto>("Servis geçmişi", () => api.Get<List<OrderDto>>($"orders?vehicleId={vehicle.Id}"));
        history.Action("Servisi aç", Icons.Open, () => { OrderForm.ShowFor(this, api, history.Selected().Id); return LoadAsync(); });
        plans = new TablePage<MaintenanceDto>("Bakım planları", () => api.Get<List<MaintenanceDto>>($"maintenance?vehicleId={vehicle.Id}"));

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(new XtraTabPage { Text = "Servis geçmişi", Controls = { history } });
        tabs.TabPages.Add(new XtraTabPage { Text = "Bakım planları", Controls = { plans } });

        Controls.Add(tabs);
        Controls.Add(StatCard.Row(serviceCount, spent, lastService, due));
        Controls.Add(Ui.Title($"{vehicle.Plate} • {vehicle.Brand} {vehicle.Model} ({vehicle.Year}) • {vehicle.Mileage:N0} km • {vehicle.Customer}"));
    }

    public static async Task ShowFor(IWin32Window owner, IApiClient api, VehicleDto vehicle)
    {
        using var form = new VehicleHealthForm(api, vehicle);
        await form.LoadAsync();
        form.ShowDialog(owner);
    }

    private async Task LoadAsync()
    {
        await history.Reload();
        await plans.Reload();
        var orders = (history.Grid.DataSource as List<OrderDto> ?? []).Where(o => o.Status != "Cancelled").ToList();
        var duePlans = (plans.Grid.DataSource as List<MaintenanceDto> ?? []).Count(p => p.Due);
        serviceCount.Value = orders.Count.ToString();
        spent.Value = orders.Where(o => o.Status == "Completed").Sum(o => o.Total).ToString("N2") + " TL";
        lastService.Value = orders.Count == 0 ? "-" : orders.Max(o => o.Date).ToString("dd.MM.yyyy");
        due.Value = duePlans.ToString();
    }
}
