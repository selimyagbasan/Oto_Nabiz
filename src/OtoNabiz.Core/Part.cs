namespace OtoNabiz.Core;

public class Part : Entity, IActivatable
{
    public const string Piece = "adet";
    public const string Litre = "litre";
    public const decimal MaxStock = 1_000_000;
    private string unit = Piece;

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";

    /// <summary>Yalnızca "adet" veya "litre" kabul edilir.</summary>
    public string Unit
    {
        get => unit;
        set => unit = value is Piece or Litre ? value : throw new BusinessException("Birim adet veya litre olmalıdır.");
    }

    /// <summary>Stok dışarıdan doğrudan değiştirilemez; yalnızca <see cref="ChangeStock"/> ile.</summary>
    public decimal Stock { get; private set; }

    public decimal MinStock { get; set; }
    public decimal SalePrice { get; set; }
    public bool Active { get; set; } = true;
    public bool IsLow => Active && Stock <= MinStock;

    /// <summary>Miktarın birime uygun olup olmadığını kontrol eder (adet tam sayı, litre en fazla 3 ondalık).</summary>
    public bool FitsUnit(decimal quantity) =>
        decimal.Round(quantity, 3) == quantity && (Unit != Piece || quantity == decimal.Truncate(quantity));

    public void ChangeStock(decimal delta)
    {
        if (delta == 0 || !FitsUnit(delta))
            throw new BusinessException("Miktar sıfır olamaz; adet tam sayı, litre en fazla üç ondalık olmalıdır.");
        if (Stock + delta < 0)
            throw new BusinessException($"{Name}: stok yetersiz. Mevcut: {Stock} {Unit}.", 409);
        if (Stock + delta > MaxStock)
            throw new BusinessException("Stok üst sınırı aşıldı.");
        Stock += delta;
    }

    public override string ToString() => $"{Name} ({Code})";
}
