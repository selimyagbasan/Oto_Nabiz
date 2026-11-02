namespace OtoNabiz.Core;

/// <summary>
/// Tüm veritabanı kayıtlarının ortak atası (kalıtım).
/// <see cref="Version"/> her güncellemede yenilenir; eski ekrandan gelen
/// değişikliklerin yeni veriyi sessizce ezmesini engeller (iyimser eşzamanlılık).
/// </summary>
public abstract class Entity
{
    public int Id { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
