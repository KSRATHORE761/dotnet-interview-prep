public class SqlOrderRepository : IOrderRepository
{
    public Order? Get(int id)
    {
        Console.WriteLine($"[DB] Loading order {id}");
        return id switch
        {
            1 => new Order(1,"Asha", 1200m),
            2 => new Order(2,"Ravi", 800m),
            _=> null
        };
    }
}