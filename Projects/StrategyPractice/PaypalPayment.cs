namespace StrategyPractice;
public class PaypalPayment : IPaymentStrategy
{
    public string Method => "paypal";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: amount * 0.03m);  // 3% fee
}