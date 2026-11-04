namespace OtoNabiz.Core;

/// <summary>
/// Servis kalemlerinin soyut atası. Parça ve işçilik satırları ortak alanları
/// buradan devralır; tutar hesabı ve tür adı alt sınıflarda tanımlanır (çok biçimlilik).
/// </summary>
public abstract class ServisKalemi : Entity, ITutarHesaplanabilir
{
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Ekranda gösterilen tür adı ("Parça" / "İşçilik").</summary>
    public abstract string TurAdi { get; }

    public abstract decimal TutarHesapla();

    protected static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}

/// <summary>Stoktan düşülen parça satırı. Fiyat, satır eklendiği andaki katalog fiyatıdır.</summary>
public class ParcaKalemi : ServisKalemi
{
    public int PartId { get; set; }
    public Part Part { get; set; } = null!;
    public override string TurAdi => "Parça";
    public override decimal TutarHesapla() => Round(Quantity * UnitPrice);
}

/// <summary>İşçilik satırı (saat veya adet × birim ücret). Stok etkisi yoktur.</summary>
public class IscilikKalemi : ServisKalemi
{
    public override string TurAdi => "İşçilik";
    public override decimal TutarHesapla() => Round(Quantity * UnitPrice);
}
