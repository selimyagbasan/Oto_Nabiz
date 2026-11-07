using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Core;

namespace OtoNabiz.Data;

/// <summary>
/// <see cref="IRepository{T}"/> arayüzünün EF Core ile gerçekleştirilmesi.
/// Kaydetme işlemi burada yapılmaz; tek bir işlem (transaction) içinde
/// birden fazla değişikliği <see cref="AppDbContext"/> birlikte kaydeder.
/// </summary>
public sealed class EfRepository<T>(AppDbContext db) : IRepository<T> where T : Entity
{
    public IQueryable<T> Query() => db.Set<T>();

    public async Task<T> GetAsync(int id) =>
        await db.Set<T>().FindAsync(id) ?? throw new BusinessException("Kayıt bulunamadı.", 404);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) => db.Set<T>().AnyAsync(predicate);

    public void Add(T entity) => db.Set<T>().Add(entity);

    public void Remove(T entity) => db.Set<T>().Remove(entity);
}
