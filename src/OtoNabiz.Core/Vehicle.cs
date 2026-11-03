namespace OtoNabiz.Core;

public class Vehicle : Entity, IActivatable
{
    public const int MinPlateLength = 3;
    private string plate = "";
    private int mileage;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    /// <summary>Plaka boşluksuz ve büyük harfe çevrilerek saklanır.</summary>
    public string Plate
    {
        get => plate;
        set => plate = NormalizePlate(value);
    }

    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }

    /// <summary>Kilometre negatif olamaz.</summary>
    public int Mileage
    {
        get => mileage;
        set => mileage = value >= 0 ? value : throw new BusinessException("Kilometre negatif olamaz.");
    }

    public bool Active { get; set; } = true;

    /// <summary>Kilometre yalnızca ileri alınabilir; servis kabulünde çağrılır.</summary>
    public void RecordMileage(int value) => Mileage = Math.Max(Mileage, value);

    public static string NormalizePlate(string value)
    {
        var normalized = string.Concat((value ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        if (normalized.Length < MinPlateLength || !normalized.All(char.IsLetterOrDigit))
            throw new BusinessException("Plaka harf ve rakamlardan oluşmalıdır.");
        return normalized;
    }

    public override string ToString() => $"{Plate} • {Brand} {Model}";
}
