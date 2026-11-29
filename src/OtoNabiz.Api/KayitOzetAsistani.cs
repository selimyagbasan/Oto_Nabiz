using System.Globalization;
using System.Text;
using System.Text.Json;
using OtoNabiz.Contracts;
using OtoNabiz.Core;

namespace OtoNabiz.Api;

/// <summary>
/// İnternet veya anahtar gerektirmeyen, kural tabanlı yedek asistan.
/// Sorudaki anahtar kelimelere göre (parça, bakım, ücret…) kayıtlardan özet çıkarır.
/// </summary>
public sealed class KayitOzetAsistani : IAracAsistani
{
    private const int RecentServiceCount = 3;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Soru kelimesi → ilgili bölüm. Sözlük sayesinde yeni konu eklemek tek satırdır.</summary>
    private static readonly Dictionary<string, Func<AracBaglami, string>> Topics = new()
    {
        ["parça"] = PartsSection,
        ["değiş"] = PartsSection,
        ["bakım"] = MaintenanceSection,
        ["ücret"] = MoneySection,
        ["tutar"] = MoneySection,
        ["ödeme"] = MoneySection,
        ["borç"] = MoneySection,
        ["toplam"] = MoneySection
    };

    public string Ad => "Çevrimdışı özet";

    /// <summary>Sayı ve tarihleri sunucu dilinden bağımsız olarak Türkçe biçimlendirir.</summary>
    private static string Tr(FormattableString text) => text.ToString(Turkish);

    public Task<AsistanYaniti> Answer(string context, List<ChatMessage> history, string question, CancellationToken ct)
    {
        var data = JsonSerializer.Deserialize<AracBaglami>(context, JsonOptions)
            ?? throw new BusinessException("Araç bağlamı okunamadı.");
        var lower = question.ToLower(Turkish);
        var sections = Topics.Where(t => lower.Contains(t.Key)).Select(t => t.Value).Distinct().ToList();
        if (sections.Count == 0) sections = [GeneralSection, MaintenanceSection];

        var text = new StringBuilder(Tr($"{data.Brand} {data.Model} ({data.Year}), kayıtlı {data.Mileage:N0} km.\n"));
        foreach (var section in sections) text.AppendLine().AppendLine(section(data));
        return Task.FromResult(new AsistanYaniti(text.ToString().TrimEnd(), Ad));
    }

    private static string GeneralSection(AracBaglami d)
    {
        if (d.Orders.Count == 0) return "Seçili aralıkta servis kaydı bulunmuyor.";
        var recent = d.Orders.OrderByDescending(o => o.Date).Take(RecentServiceCount)
            .Select(o => Tr($"• Servis #{o.Id} ({o.Date:dd.MM.yyyy}, {o.Mileage:N0} km): {o.Complaint}. {o.Findings}").TrimEnd());
        return $"Seçili aralıkta {d.Orders.Count} servis kaydı var. Son işlemler:\n" + string.Join("\n", recent);
    }

    private static string PartsSection(AracBaglami d)
    {
        var parts = d.Orders
            .SelectMany(o => o.Lines.Select(l => (Order: o, Line: l)))
            .GroupBy(x => x.Line.Description)
            .Select(g => Tr($"• {g.Key}: {g.Count()} kez (son: Servis #{g.Max(x => x.Order.Id)}, {g.Max(x => x.Order.Date):dd.MM.yyyy})"))
            .ToList();
        return parts.Count == 0 ? "Kayıtlarda kullanılan parça/işçilik bulunmuyor." : "Kullanılan parça ve işçilikler:\n" + string.Join("\n", parts);
    }

    private static string MaintenanceSection(AracBaglami d)
    {
        if (d.Maintenance.Count == 0) return "Açık bakım planı bulunmuyor.";
        var plans = d.Maintenance.Select(p =>
            Tr($"• {p.Title}: {(p.DueDate is { } date ? date.ToString("dd.MM.yyyy") : "-")} / {(p.DueMileage is { } km ? km.ToString("N0", Turkish) + " km" : "-")}{(p.Due ? " — ZAMANI GELDİ" : "")}"));
        return "Açık bakım planları:\n" + string.Join("\n", plans);
    }

    private static string MoneySection(AracBaglami d)
    {
        var total = d.Orders.Sum(o => o.Total);
        var unpaid = d.Orders.Where(o => o.Status == "Completed" && !o.Paid).Sum(o => o.Total);
        return Tr($"Seçili aralıkta servis toplamı {total:N2} TL; ödenmemiş tamamlanan servis tutarı {unpaid:N2} TL.");
    }
}
