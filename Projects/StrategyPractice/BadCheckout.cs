namespace StrategyPractice;

public class BadCheckout
{
    public void Pay(string method, decimal amount)
    {
        if(method == "card")
        {
            Console.WriteLine($"Card: {amount}");
        }
        else if(method=="paypal") Console.WriteLine($"Paypal: {amount}");
        else if(method=="upi") Console.WriteLine($"UPI: {amount}");

        // // Every new method means editing this class (violates Open/Closed)
    }
}