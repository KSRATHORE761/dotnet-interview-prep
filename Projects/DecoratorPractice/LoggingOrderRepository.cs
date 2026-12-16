public class LoggingOrderRepository(IOrderRepository inner) : IOrderRepository
{
    public Order? Get(int id)
    {
        Console.WriteLine($"[Log] Get({id}) called");
        var order = inner.Get(id);                                   // Delegate to the wrapped object
        Console.WriteLine($"[Log] Get({id}) returned {(order is null ? "null" : "an order")}");
        return order;
    }
}