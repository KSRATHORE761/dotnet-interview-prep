public class BadOrderRepository
{
    private readonly Dictionary<int, Order> _cache= new();
    public Order? Get(int id)
    {
        Console.WriteLine($"[Log] Get({id}) called");
        if(_cache.TryGetValue(id, out var cached))
        {
            Console.WriteLine("[Cache] HIT");
            return cached;
        }
        Console.WriteLine($"[DB] Loading order {id}");   
        var order = id ==1 ? new Order(1,"Asha", 1200m) : null;
        if(order is not null) _cache[id] = order;
        return order;
        // Three responsibilities in one class. Want logging WITHOUT caching?
        // Want to reorder them? You have to edit this class (or create subclass combinations).
    }
}