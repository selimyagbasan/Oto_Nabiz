using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Api;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>API üzerinden iş kuralı, yetki ve eşzamanlılık testleri.</summary>
public class WorkshopTests(AppFixture app) : IClassFixture<AppFixture>
{
    private Task<HttpResponseMessage> CompleteAs(HttpClient client, int order, Guid version) =>
        client.PostAsJsonAsync($"/api/orders/{order}/complete", new VersionRequest(version));

    private Task<Part> LoadPart(int id) => app.Db(async db => (await db.Parts.FindAsync(id))!);

    [Fact]
    public async Task Last_part_only_one_of_two_orders_completes()
    {
        var a = await app.Scenario();
        var b = await app.Db(async db =>
        {
            var original = await db.Orders.SingleAsync(x => x.Id == a.Order);
            var order = new WorkOrder
            {
                VehicleId = original.VehicleId,
                Complaint = "İkinci servis",
                Lines = [new ParcaKalemi { PartId = a.Part, Description = "Son parça", Quantity = 1, UnitPrice = 100 }]
            };
            db.Add(order);
            await db.SaveChangesAsync();
            return (order.Id, order.Version);
        });

        var responses = await Task.WhenAll(CompleteAs(app.Admin, a.Order, a.Version), CompleteAs(app.Staff, b.Id, b.Version));

        Assert.Single(responses, x => x.IsSuccessStatusCode);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(0, (await LoadPart(a.Part)).Stock);
        Assert.Equal(1, await app.Db(db => db.StockMovements.CountAsync(x => x.PartId == a.Part)));
    }

    [Fact]
    public async Task Retried_completion_does_not_deduct_twice()
    {
        var x = await app.Scenario(stock: 3);
        for (var i = 0; i < 2; i++) (await CompleteAs(app.Admin, x.Order, x.Version)).EnsureSuccessStatusCode();

        Assert.Equal(2, (await LoadPart(x.Part)).Stock);
        Assert.Equal(1, await app.Db(db => db.StockMovements.CountAsync(m => m.PartId == x.Part)));
    }

    [Fact]
    public async Task Failing_second_part_rolls_back_entire_completion()
    {
        var x = await app.Scenario(stock: 4);
        await app.Db(async db =>
        {
            var missing = new Part { Code = Guid.NewGuid().ToString("N"), Name = "Eksik parça", SalePrice = 50 };
            db.Add(new ParcaKalemi { WorkOrderId = x.Order, Part = missing, Description = "Eksik", Quantity = 1, UnitPrice = 50 });
            return await db.SaveChangesAsync();
        });

        var response = await CompleteAs(app.Admin, x.Order, x.Version);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(4, (await LoadPart(x.Part)).Stock);
        Assert.Equal(OrderStatus.Open, await app.Db(async db => (await db.Orders.FindAsync(x.Order))!.Status));
        Assert.False(await app.Db(db => db.StockMovements.AnyAsync(m => m.WorkOrderId == x.Order)));
    }

    [Fact]
    public async Task Staff_cannot_change_part_price_or_correct_stock()
    {
        var x = await app.Scenario();
        var p = await LoadPart(x.Part);

        var update = await app.Staff.PutAsJsonAsync($"/api/parts/{x.Part}", new PartInput(p.Code, p.Name, p.Unit, 0, 1, true, p.Version));
        var correction = await app.Staff.PostAsJsonAsync($"/api/parts/{x.Part}/corrections", new StockInput(Guid.NewGuid(), 1, "x", p.Version));

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, correction.StatusCode);
    }

    [Fact]
    public async Task Historical_price_does_not_change_with_catalog()
    {
        var x = await app.Scenario();
        var p = await LoadPart(x.Part);
        (await app.Admin.PutAsJsonAsync($"/api/parts/{x.Part}", new PartInput(p.Code, p.Name, p.Unit, 0, 900, true, p.Version))).EnsureSuccessStatusCode();

        var order = await app.Admin.GetFromJsonAsync<OrderDto>($"/api/orders/{x.Order}");

        Assert.Equal(100, order!.Total);
    }

    [Fact]
    public async Task Stale_edit_rejected()
    {
        var x = await app.Scenario();
        var p = await LoadPart(x.Part);
        var input = new PartInput(p.Code, p.Name, p.Unit, 0, 200, true, p.Version);
        (await app.Admin.PutAsJsonAsync($"/api/parts/{x.Part}", input)).EnsureSuccessStatusCode();

        var stale = await app.Admin.PutAsJsonAsync($"/api/parts/{x.Part}", input with { SalePrice = 300 });

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Fact]
    public async Task Completed_lines_are_immutable()
    {
        var x = await app.Scenario();
        (await CompleteAs(app.Admin, x.Order, x.Version)).EnsureSuccessStatusCode();
        var o = await app.Admin.GetFromJsonAsync<OrderDto>($"/api/orders/{x.Order}");

        var response = await app.Admin.PostAsJsonAsync($"/api/orders/{x.Order}/lines", new LineInput("Labor", null, "x", 1, 10, o!.Version));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Stock_receipt_retry_is_idempotent()
    {
        var x = await app.Scenario();
        var p = await LoadPart(x.Part);
        var request = new StockInput(Guid.NewGuid(), 2, "İrsaliye", p.Version);

        for (var i = 0; i < 2; i++) (await app.Staff.PostAsJsonAsync($"/api/parts/{x.Part}/receipts", request)).EnsureSuccessStatusCode();

        Assert.Equal(3, (await LoadPart(x.Part)).Stock);
    }

    [Fact]
    public async Task Ai_context_does_not_include_customer_identifiers()
    {
        var x = await app.Scenario();
        var vehicleId = await app.Db(async db => (await db.Orders.FindAsync(x.Order))!.VehicleId);

        var response = await app.Admin.PostAsJsonAsync($"/api/vehicles/{vehicleId}/chat",
            new ChatInput(DateTime.Today.AddDays(-1), DateTime.Today, "Triger değişmiş mi?", []));

        response.EnsureSuccessStatusCode();
        Assert.DoesNotContain("Private Customer", app.Ai.Context);
        Assert.DoesNotContain("05551234567", app.Ai.Context);
        Assert.DoesNotContain("Plate", app.Ai.Context);
        // Maskeleme tarihleri (…-23T00:00) plaka sanıp bozmamalı; çevrimdışı asistan bu bağlamı okuyabilmelidir.
        Assert.DoesNotContain("[plaka]", app.Ai.Context);
        var offline = await new KayitOzetAsistani().Answer(app.Ai.Context, [], "Toplam servis ücreti ne kadar?", default);
        Assert.Contains("TL", offline.Metin);
        var chat = await response.Content.ReadFromJsonAsync<ChatResponse>();
        Assert.Contains("Kayıtlarda", chat!.Answer);
        Assert.Equal("Test", chat.Source);
    }

    [Fact]
    public async Task Anonymous_requests_rejected()
    {
        using var client = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/customers")).StatusCode);
    }

    [Fact]
    public async Task Invalid_input_rejected()
    {
        var response = await app.Admin.PostAsJsonAsync("/api/customers", new CustomerInput("", "", "", true, Guid.Empty));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_plate_rejected_with_message()
    {
        var x = await app.Scenario();
        var customerId = await app.Db(async db => (await db.Orders.Include(o => o.Vehicle).SingleAsync(o => o.Id == x.Order)).Vehicle.CustomerId);

        var response = await app.Admin.PostAsJsonAsync("/api/vehicles", new VehicleInput(customerId, "34-AB", "Test", "Test", 2020, 0, true, Guid.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Plaka", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Referenced_vehicle_cannot_be_deleted()
    {
        var x = await app.Scenario();
        var v = await app.Db(db => db.Orders.Where(o => o.Id == x.Order).Select(o => o.Vehicle).SingleAsync());

        var response = await app.Admin.DeleteAsync($"/api/vehicles/{v.Id}?version={v.Version}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Payment_and_reports_use_recorded_amounts()
    {
        var x = await app.Scenario();
        await app.Db(async db =>
        {
            (await db.Orders.FindAsync(x.Order))!.Date = new DateTime(2001, 1, 15);
            return await db.SaveChangesAsync();
        });
        var order = await app.Admin.GetFromJsonAsync<OrderDto>($"/api/orders/{x.Order}");
        (await CompleteAs(app.Admin, x.Order, order!.Version)).EnsureSuccessStatusCode();
        order = await app.Admin.GetFromJsonAsync<OrderDto>($"/api/orders/{x.Order}");
        (await app.Admin.PutAsJsonAsync($"/api/orders/{x.Order}/payment", new PaymentInput(true, order!.Version))).EnsureSuccessStatusCode();

        var report = await app.Admin.GetFromJsonAsync<ReportDto>("/api/reports?from=2001-01-01&to=2001-01-31");

        Assert.Equal(100, report!.ServiceTotal);
        Assert.Equal(0, report.CollectedTotal); // tahsilat bugün yapıldı, Ocak 2001 aralığında değil
    }
}
