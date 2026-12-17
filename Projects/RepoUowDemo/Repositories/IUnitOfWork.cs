public interface IUnitOfWork
{
    IRepository<Product> Products{get;}
    IRepository<Order> Orders{get;}
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}