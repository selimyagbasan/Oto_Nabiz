namespace OtoNabiz.Core;

/// <summary>
/// Silinmek yerine pasife alınabilen kayıtlar (müşteri, araç, parça).
/// Geçmişi olan bir kayıt silinemez; bu arayüz sayesinde iş katmanı
/// tüm bu türlere aynı şekilde davranabilir.
/// </summary>
public interface IActivatable
{
    bool Active { get; set; }
}

/// <summary>Tutarı hesaplanabilen nesneler (servis kalemleri ve servis kaydının kendisi).</summary>
public interface ITutarHesaplanabilir
{
    decimal TutarHesapla();
}

/// <summary>
/// Generic depo (Repository) arayüzü. İş mantığı veri erişim teknolojisini
/// (EF Core) bilmeden kayıt bulur, ekler ve siler.
/// </summary>
public interface IRepository<T> where T : Entity
{
    IQueryable<T> Query();
    Task<T> GetAsync(int id);
    Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
    void Add(T entity);
    void Remove(T entity);
}
