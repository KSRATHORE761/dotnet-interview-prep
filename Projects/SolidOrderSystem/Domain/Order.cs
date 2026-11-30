namespace SolidOrderSystem.Domain;

public abstract class Order
{
    public int Id { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public List<string> Items { get; set; } = new();
    public decimal Total { get; set; }
    public decimal FinalTotal { get; set; }
}

public class PhysicalOrder:Order, IShippable
{
    public string ShippingAddress{get;set;} = string.Empty;
    public void Ship()
    {
        Console.WriteLine($"[Shipping] Dispatching Order #{Id} to {ShippingAddress}");
    }
}

public class DigitalOrder : Order
{
    public string DownloadUrl{get;set;} = string.Empty;
}