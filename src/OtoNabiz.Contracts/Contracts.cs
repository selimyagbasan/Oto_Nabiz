using System.ComponentModel.DataAnnotations;

namespace OtoNabiz.Contracts;

// İstemci ile sunucu arasında taşınan istek/yanıt sözleşmeleri.
// Girdi doğrulamaları (DataAnnotations) hem API'de otomatik çalışır hem de belgeleme görevi görür.

/// <summary>Kimliği ve sürümü olan her liste kaydı; istemcideki generic sayfalar bu arayüzle çalışır.</summary>
public interface IVersionedDto
{
    int Id { get; }
    Guid Version { get; }
}

// ---------- Kimlik ----------

public record VersionRequest(Guid Version);

public record LoginRequest(
    [Required, StringLength(100)] string UserName,
    [Required, StringLength(128)] string Password);

public record TokenResponse(string AccessToken, int ExpiresIn);

public record MeResponse(string UserName, string Role);

public record UserDto(string Id, string UserName, string Role, bool Active);

public record UserInput(
    [Required, StringLength(100, MinimumLength = 3)] string UserName,
    [Required, StringLength(128, MinimumLength = 10)] string Password,
    [RegularExpression("Admin|Staff")] string Role);

public record UserStateInput(bool Active);

// ---------- Müşteri ve araç ----------

public record CustomerInput(
    [Required, StringLength(150)] string Name,
    [Required, StringLength(30)] string Phone,
    [StringLength(2000)] string Notes,
    bool Active,
    Guid Version);

public record CustomerDto(int Id, string Name, string Phone, string Notes, bool Active, Guid Version) : IVersionedDto;

public record VehicleInput(
    [Range(1, int.MaxValue)] int CustomerId,
    [Required, StringLength(20)] string Plate,
    [Required, StringLength(80)] string Brand,
    [Required, StringLength(80)] string Model,
    [Range(1900, 2100)] int Year,
    [Range(0, 5_000_000)] int Mileage,
    bool Active,
    Guid Version);

public record VehicleDto(
    int Id, int CustomerId, string Customer, string Plate, string Brand, string Model,
    int Year, int Mileage, bool Active, Guid Version) : IVersionedDto;

// ---------- Parça ve stok ----------

public record PartInput(
    [Required, StringLength(50)] string Code,
    [Required, StringLength(150)] string Name,
    [Required, RegularExpression("adet|litre")] string Unit,
    [Range(0, 1_000_000)] decimal MinStock,
    [Range(0, 10_000_000)] decimal SalePrice,
    bool Active,
    Guid Version);

public record PartDto(
    int Id, string Code, string Name, string Unit, decimal Stock, decimal MinStock,
    decimal SalePrice, bool Active, Guid Version) : IVersionedDto;

public record StockInput(
    Guid RequestId,
    [Range(typeof(decimal), "-1000000", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    decimal Quantity,
    [Required, StringLength(300)] string Note,
    Guid Version);

public record StockDto(
    int Id, int PartId, string Part, decimal Quantity, string Note, string CreatedBy,
    DateTimeOffset CreatedAt, int? WorkOrderId);

// ---------- Servis ----------

public record OrderInput(
    [Range(1, int.MaxValue)] int VehicleId,
    DateTime Date,
    [Range(0, 5_000_000)] int Mileage,
    [Required, StringLength(2000)] string Complaint,
    [StringLength(4000)] string Findings,
    Guid Version);

public record LineInput(
    [Required, RegularExpression("Part|Labor")] string Kind,
    int? PartId,
    [Required, StringLength(300)] string Description,
    [Range(typeof(decimal), "0.001", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    decimal Quantity,
    [Range(0, 10_000_000)] decimal UnitPrice,
    Guid Version);

public record LineDto(int Id, string Kind, int? PartId, string Description, decimal Quantity, decimal UnitPrice, decimal Total);

public record OrderDto(
    int Id, int VehicleId, string Plate, string Customer, DateTime Date, int Mileage,
    string Complaint, string Findings, string Status, bool Paid, DateTimeOffset? PaidAt,
    decimal Total, Guid Version, List<LineDto> Lines) : IVersionedDto;

public record PaymentInput(bool Paid, Guid Version);

// ---------- Bakım ----------

public record MaintenanceInput(
    [Range(1, int.MaxValue)] int VehicleId,
    [Required, StringLength(200)] string Title,
    DateTime? DueDate,
    [Range(0, 5_000_000)] int? DueMileage,
    bool Done,
    Guid Version);

public record MaintenanceDto(
    int Id, int VehicleId, string Plate, string Title, DateTime? DueDate,
    int? DueMileage, bool Done, bool Due, Guid Version) : IVersionedDto;

// ---------- Rapor ve özet ----------

public record DashboardDto(int OpenOrders, int LowStockParts, int DueMaintenance, decimal UnpaidTotal);

public record ChartPoint(string Label, decimal Amount);

public record PartUsage(string Part, string Unit, decimal Quantity, decimal Total);

public record ReportDto(decimal ServiceTotal, decimal CollectedTotal, List<ChartPoint> Monthly, List<PartUsage> Parts);

// ---------- Yapay zekâ asistanı ----------

public record ChatMessage(
    [Required, RegularExpression("user|assistant")] string Role,
    [Required, StringLength(4000)] string Content);

public record ChatInput(
    DateTime From,
    DateTime To,
    [Required, StringLength(2000)] string Question,
    [MaxLength(10)] List<ChatMessage> History);

/// <summary>Source: yanıtı üreten kaynak ("Gemini" veya "Çevrimdışı özet").</summary>
public record ChatResponse(string Answer, DateTime From, DateTime To, int RecordCount, string Source = "");
