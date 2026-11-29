namespace OtoNabiz.Api;

/// <summary>
/// Asistana gönderilen araç bağlamı. Müşteri adı, telefon ve plaka bilinçli olarak yer almaz.
/// Hem bulut modeline JSON olarak gönderilir hem de çevrimdışı asistan tarafından okunur.
/// </summary>
public record AracBaglami(
    string Brand,
    string Model,
    int Year,
    int Mileage,
    DateTime From,
    DateTime To,
    List<ServisOzeti> Orders,
    List<BakimOzeti> Maintenance);

public record ServisOzeti(
    int Id,
    DateTime Date,
    int Mileage,
    string Complaint,
    string Findings,
    string Status,
    decimal Total,
    bool Paid,
    List<KalemOzeti> Lines);

public record KalemOzeti(string Description, decimal Quantity, decimal UnitPrice);

public record BakimOzeti(string Title, DateTime? DueDate, int? DueMileage, bool Due);
