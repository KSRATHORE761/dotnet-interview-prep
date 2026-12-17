using Microsoft.EntityFrameworkCore;

public class EfRepository<T>(ShopContext db) : IRepository<T> where T: class
{
    public Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Set<T>().FindAsync(new object[] { id }, ct).AsTask();

    public Task<List<T>> ListAsync(CancellationToken ct = default) =>
        db.Set<T>().ToListAsync(ct);
    
    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await db.Set<T>().AddAsync(entity, ct);
    
    public void Remove(T entity) => db.Set<T>().Remove(entity);

}