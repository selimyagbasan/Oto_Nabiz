using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OtoNabiz.Api;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Veritabanı gerektirmeyen birim testleri: alan nesneleri ve yapay zekâ katmanı.</summary>
public class UnitTests
{
    // ---------- Alan nesneleri ----------

    [Fact]
    public void Part_rejects_fractional_count_and_negative_stock()
    {
        var part = new Part { Name = "Filtre", Unit = Part.Piece };
        Assert.Throws<BusinessException>(() => part.ChangeStock(0.5m));
        Assert.Throws<BusinessException>(() => part.ChangeStock(-1));
    }

    [Fact]
    public void Part_rejects_unknown_unit()
    {
        Assert.Throws<BusinessException>(() => new Part { Unit = "kutu" });
    }

    [Fact]
    public void Vehicle_plate_is_normalized_and_validated()
    {
        var car = new Vehicle { Plate = " 34 ab 123 " };
        Assert.Equal("34AB123", car.Plate);
        Assert.Throws<BusinessException>(() => car.Plate = "34-AB");
        Assert.Throws<BusinessException>(() => car.Mileage = -1);
    }

    [Fact]
    public void Vehicle_mileage_only_moves_forward()
    {
        var car = new Vehicle { Mileage = 1000 };
        car.RecordMileage(500);
        Assert.Equal(1000, car.Mileage);
        car.RecordMileage(1500);
        Assert.Equal(1500, car.Mileage);
    }

    [Fact]
    public void Customer_name_cannot_be_empty()
    {
        Assert.Throws<BusinessException>(() => new Customer { Name = "  " });
    }

    [Fact]
    public void Maintenance_uses_date_or_recorded_mileage()
    {
        var plan = new MaintenancePlan { Vehicle = new Vehicle { Mileage = 100 }, DueMileage = 100, DueDate = DateTime.Today.AddDays(10) };
        Assert.True(plan.IsDue(DateTime.Today));
        plan.Done = true;
        Assert.False(plan.IsDue(DateTime.Today));
    }

    [Fact]
    public void Lines_round_currency_consistently_through_base_type()
    {
        ServisKalemi part = new ParcaKalemi { Quantity = 1.125m, UnitPrice = 10 };
        ServisKalemi labor = new IscilikKalemi { Quantity = 1.125m, UnitPrice = 10 };
        Assert.Equal(11.25m, part.TutarHesapla());
        Assert.Equal(part.TutarHesapla(), labor.TutarHesapla());
        Assert.Equal("Parça", part.TurAdi);
        Assert.Equal("İşçilik", labor.TurAdi);
    }

    [Fact]
    public void Work_order_state_transitions_are_enforced()
    {
        var order = new WorkOrder();
        Assert.Throws<BusinessException>(order.Complete); // kalem yok
        Assert.Throws<BusinessException>(() => order.SetPaid(true)); // tamamlanmadı
        order.Lines.Add(new IscilikKalemi { Quantity = 1, UnitPrice = 100 });
        order.Complete();
        order.SetPaid(true);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.NotNull(order.PaidAt);
        Assert.Throws<BusinessException>(order.Cancel);
    }

    // ---------- Yapay zekâ ----------

    private static readonly string SampleContext = JsonSerializer.Serialize(new AracBaglami(
        "Renault", "Clio", 2020, 65000, DateTime.Today.AddYears(-1), DateTime.Today,
        [new ServisOzeti(7, DateTime.Today, 65000, "Periyodik bakım", "Yağ değişti", "Completed", 1500, false,
            [new KalemOzeti("Motor yağı", 4, 300)])],
        [new BakimOzeti("Fren kontrolü", DateTime.Today, null, true)]));

    [Fact]
    public async Task Missing_ai_key_is_reported()
    {
        var assistant = new OpenAiUyumluAsistan(new HttpClient(), new ConfigurationBuilder().Build());
        var e = await Assert.ThrowsAsync<BusinessException>(() => assistant.Answer("", [], "test", default));
        Assert.Equal(503, e.Status);
    }

    [Fact]
    public async Task Provider_quota_is_reported()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-not-a-real-key" })
            .Build();
        var assistant = new OpenAiUyumluAsistan(new HttpClient(new StatusHandler(HttpStatusCode.TooManyRequests)), config);
        var e = await Assert.ThrowsAsync<BusinessException>(() => assistant.Answer("", [], "test", default));
        Assert.Equal(429, e.Status);
    }

    [Fact]
    public async Task Offline_assistant_answers_from_records()
    {
        var answer = await new KayitOzetAsistani().Answer(SampleContext, [], "Hangi parçalar değişti, bakım ne zaman?", default);
        Assert.Contains("Motor yağı", answer.Metin);
        Assert.Contains("Fren kontrolü", answer.Metin);
        Assert.Contains("ZAMANI GELDİ", answer.Metin);
    }

    [Fact]
    public async Task Fallback_assistant_is_used_when_cloud_fails()
    {
        var cloud = new OpenAiUyumluAsistan(new HttpClient(), new ConfigurationBuilder().Build()); // anahtar yok
        var assistant = new YedekliAsistan(cloud, new KayitOzetAsistani(), NullLogger<YedekliAsistan>.Instance);

        var answer = await assistant.Answer(SampleContext, [], "Toplam ücret ne kadar?", default);

        Assert.Equal("Çevrimdışı özet", answer.Kaynak);
        Assert.Contains("1.500,00 TL", answer.Metin);
    }

    private sealed class StatusHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(status));
    }
}
