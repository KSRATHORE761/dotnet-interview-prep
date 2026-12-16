namespace StrategyPractice;
public class UpiPayment : IPaymentStrategy
{
    public string Method => "upi";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: amount * 0.03m);  // 3% fee
}