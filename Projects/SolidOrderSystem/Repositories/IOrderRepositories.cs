using SolidOrderSystem.Domain;

namespace SolidOrderSystem.Repositories;

public interface IReadOrderRepository
{
    Order? GetById(int id);
    IEnumerable<Order> GetAll();
}
public interface IWriteOrderRepository
{
    void save(Order order);
}
public class InMemoryOrderRepository : IReadOrderRepository, IWriteOrderRepository
{
    private readonly List<Order> _orders = new();

    public IEnumerable<Order> GetAll() => _orders.AsReadOnly();

    public Order? GetById(int id)
    {
        return _orders.FirstOrDefault(o=> o.Id == id);
    }

    public void save(Order order)
    {
        order.Id = _orders.Count+1;
        _orders.Add(order);
        Console.WriteLine($"[DB] Saved Order #{order.Id} (Final Total: {order.FinalTotal:C})");
    } 
}