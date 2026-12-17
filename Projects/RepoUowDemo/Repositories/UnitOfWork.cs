public sealed class UnitOfWork(ShopContext db) : IUnitOfWork
{
    public IRepository<Product> Products{get; } = new EfRepository<Product>(db);
    public IRepository<Order> Orders{get;} = new EfRepository<Order>(db);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync();
}