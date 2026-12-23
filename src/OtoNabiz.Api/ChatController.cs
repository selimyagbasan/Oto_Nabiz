using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// Araç asistanı uç noktası. Seçili aracın tarih aralığındaki kayıtlarını toplar,
/// kişisel bilgileri maskeler ve <see cref="IAracAsistani"/> üzerinden yanıt üretir.
/// </summary>
[ApiController, Authorize, Route("api/vehicles/{id:int}/chat")]
public partial class ChatController(AppDbContext db, Workshop shop, IAracAsistani assistant) : ControllerBase
{
    private const int MaxOrders = 20;
    private const int MaxHistory = 10;
    private const int MaxMessageLength = 4000;
    private const int MaxContextLength = 16_000;

    [HttpPost, EnableRateLimiting("chat")]
    public async Task<ChatResponse> Chat(int id, ChatInput input, CancellationToken ct)
    {
        WorkshopController.DateRange(input.From, input.To);
        ValidateHistory(input.History);

        var vehicle = await db.Vehicles.Include(x => x.Customer).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new BusinessException("Araç bulunamadı.", 404);
        var context = await BuildContext(vehicle, input, ct);
        string Clean(string text) => Mask(text, vehicle);

        var json = Clean(JsonSerializer.Serialize(context));
        if (json.Length + input.History.Sum(x => x.Content.Length) + input.Question.Length > MaxContextLength)
            throw new BusinessException("Sohbet bağlamı uzun; yeni sohbet açın veya tarih aralığını daraltın.");

        var history = input.History.Select(x => new ChatMessage(x.Role, Clean(x.Content))).ToList();
        var answer = await assistant.Answer(json, history, Clean(input.Question), ct);
        return new(answer.Metin, input.From.Date, input.To.Date, context.Orders.Count, answer.Kaynak);
    }

    private static void ValidateHistory(List<ChatMessage>? history)
    {
        var invalid = history == null || history.Count > MaxHistory || history.Any(x =>
            x.Role is not ("user" or "assistant") || string.IsNullOrWhiteSpace(x.Content) || x.Content.Length > MaxMessageLength);
        if (invalid) throw new BusinessException("Sohbet geçmişi geçersiz.");
    }

    private async Task<AracBaglami> BuildContext(Vehicle v, ChatInput input, CancellationToken ct)
    {
        var end = input.To.Date.AddDays(1);
        var orders = await shop.Orders().AsNoTracking()
            .Where(x => x.VehicleId == v.Id && x.Date >= input.From.Date && x.Date < end && x.Status != OrderStatus.Cancelled)
            .OrderByDescending(x => x.Date)
            .Take(MaxOrders + 1)
            .ToListAsync(ct);
        if (orders.Count > MaxOrders)
            throw new BusinessException($"Bu aralıkta {MaxOrders}'den fazla servis var; doğru bağlam için tarih aralığını daraltın.");

        var plans = await db.Maintenance.AsNoTracking().Include(x => x.Vehicle)
            .Where(x => x.VehicleId == v.Id && !x.Done)
            .ToListAsync(ct);

        return new AracBaglami(
            v.Brand, v.Model, v.Year, v.Mileage, input.From.Date, input.To.Date,
            orders.Select(o => new ServisOzeti(
                o.Id, o.Date, o.Mileage, o.Complaint, o.Findings, o.Status.ToString(), o.Total, o.Paid,
                o.Lines.Select(l => new KalemOzeti(l.Description, l.Quantity, l.UnitPrice)).ToList())).ToList(),
            plans.Select(p => new BakimOzeti(p.Title, p.DueDate, p.DueMileage, p.IsDue(DateTime.Today))).ToList());
    }

    /// <summary>Plaka, müşteri adı/telefonu ve şasi numarası benzeri metinleri gizler.</summary>
    private static string Mask(string text, Vehicle v)
    {
        var tokens = new[] { v.Plate, v.Customer.Name, v.Customer.Phone }.Where(x => !string.IsNullOrWhiteSpace(x));
        foreach (var token in tokens) text = text.Replace(token, "[gizlendi]", StringComparison.OrdinalIgnoreCase);
        text = PlatePattern().Replace(text, "[plaka]");
        return VinPattern().Replace(text, "[şasi]");
    }

    /// <summary>Plaka deseni; ISO tarihteki gün ve saat ("2026-12-23T00:00") plaka sayılmaz.</summary>
    [GeneratedRegex(@"(?<!\d{4}-\d{2}-)\b\d{2}\s*[A-Za-zÇĞİÖŞÜçğıöşü]{1,3}\s*\d{2,5}\b")]
    private static partial Regex PlatePattern();

    [GeneratedRegex(@"\b[A-HJ-NPR-Z0-9]{17}\b", RegexOptions.IgnoreCase)]
    private static partial Regex VinPattern();
}
