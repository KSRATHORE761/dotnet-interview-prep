using SolidOrderSystem.Domain;

namespace SolidOrderSystem.Warehouse;

public interface IOrderPacker
{
    void Pack(Order order);
}
public interface IBreakSchedule
{
    void Eat();
    void Sleep();
}
public class HumanPacker : IOrderPacker, IBreakSchedule
{
    public void Pack(Order order) => Console.WriteLine($"[Warehouse] Human packed Order #{order.Id}");
    public void Eat() => Console.WriteLine("[Warehouse] Human on lunch break");
    public void Sleep() => Console.WriteLine("[Warehouse] Human off shift");
}
public class RobotPacker: IOrderPacker
{
    public void Pack(Order order) => Console.WriteLine($"[Warehouse] Robot packed Order #{order.Id}");
}