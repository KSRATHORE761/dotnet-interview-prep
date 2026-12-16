public class CachingOrderRepository(IOrderRepository inner) : IOrderRepository
{
    private readonly Dictionary<int, Order> _cache = new();
    public Order? Get(int id)
    {
        if(_cache.TryGetValue(id, out var cached))
        {
            Console.WriteLine($"[Cache] HIT for {id}");
            return cached; 
        }
        Console.WriteLine($"[Cache] MISS for {id}");
        var order = inner.Get(id);
        if (order is not null) _cache[id] = order;                   // Don't cache "not found"
        return order;
    }
}