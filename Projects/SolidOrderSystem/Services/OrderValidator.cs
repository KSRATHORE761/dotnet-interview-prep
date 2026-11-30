using SolidOrderSystem.Domain;

namespace SolidOrderSystem.Services;

public class OrderValidator
{
    public void Validate(Order order)
    {
        if(order.Items.Count == 0)
        {
            throw new ArgumentException("Empty Order");
        }
        if(order.Total <= 0)
        {
            throw new ArgumentException("Invalid total");
        }
    }
}