using System.Net;
using System.Net.Http.Json;
using OtoNabiz.Contracts;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Müşteri kaydından ödenmiş servise kadar uçtan uca iş akışı.</summary>
public class EndToEndTests(AppFixture app) : IClassFixture<AppFixture>
{
    private async Task<int> Post(string route, object body)
    {
        var response = await app.Admin.PostAsJsonAsync(route, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<int>();
    }

    private async Task<OrderDto> Order(int id) => (await app.Admin.GetFromJsonAsync<OrderDto>($"/api/orders/{id}"))!;

    [Fact]
    public async Task Customer_to_paid_service_and_maintenance_flow()
    {
        var customer = await Post("/api/customers", new CustomerInput("Örnek Müşteri", "00000000000", "Sentetik", true, Guid.Empty));
        var vehicle = await Post("/api/vehicles", new VehicleInput(customer, "23TEST01", "Test", "Otomobil", 2020, 50000, true, Guid.Empty));
        var part = await Post("/api/parts", new PartInput("TEST-OIL", "Motor yağı", "litre", 1, 250, true, Guid.Empty));
        var partDto = (await app.Admin.GetFromJsonAsync<List<PartDto>>("/api/parts"))!.Single(x => x.Id == part);
        await Post($"/api/parts/{part}/receipts", new StockInput(Guid.NewGuid(), 10, "Test stok girişi", partDto.Version));

        var order = await Post("/api/orders", new OrderInput(vehicle, DateTime.Today, 50000, "Periyodik bakım", "Yağ değişimi", Guid.Empty));
        await Post($"/api/orders/{order}/lines", new LineInput("Part", part, "Motor yağı", 4.5m, 1, (await Order(order)).Version));
        var labor = await Post($"/api/orders/{order}/lines", new LineInput("Labor", null, "Bakım işçiliği", 1, 500, (await Order(order)).Version));
        var update = await app.Admin.PutAsJsonAsync($"/api/orders/{order}/lines/{labor}",
            new LineInput("Labor", null, "Bakım işçiliği", 1, 600, (await Order(order)).Version));
        update.EnsureSuccessStatusCode();
        Assert.Equal(1725, (await Order(order)).Total); // 4,5 L × 250 + 600

        await Post($"/api/orders/{order}/complete", new VersionRequest((await Order(order)).Version));
        (await app.Admin.PutAsJsonAsync($"/api/orders/{order}/payment", new PaymentInput(true, (await Order(order)).Version))).EnsureSuccessStatusCode();
        var plan = await Post("/api/maintenance", new MaintenanceInput(vehicle, "Sonraki kontrol", DateTime.Today.AddMonths(6), 60000, false, Guid.Empty));

        Assert.Equal(5.5m, await app.Db(async db => (await db.Parts.FindAsync(part))!.Stock));
        var plans = await app.Admin.GetFromJsonAsync<List<MaintenanceDto>>($"/api/maintenance?vehicleId={vehicle}");
        Assert.False(plans!.Single(x => x.Id == plan).Due);
    }

    [Fact]
    public async Task Http_connection_is_rejected()
    {
        using var client = app.Factory.CreateClient(new() { BaseAddress = new Uri("http://localhost") });
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/health")).StatusCode);
    }
}
