namespace OtoNabiz.Core;

public class Customer : Entity, IActivatable
{
    private string name = "";

    /// <summary>Ad soyad; boş bırakılamaz (kapsülleme: doğrulama property içinde).</summary>
    public string Name
    {
        get => name;
        set => name = string.IsNullOrWhiteSpace(value)
            ? throw new BusinessException("Müşteri adı boş olamaz.")
            : value.Trim();
    }

    public string Phone { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool Active { get; set; } = true;

    public override string ToString() => Name;
}
