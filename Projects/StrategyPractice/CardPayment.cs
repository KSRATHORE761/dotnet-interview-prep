namespace StrategyPractice;

public class CardPayment: IPaymentStrategy
{
    public string Method => "card";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee : amount * 0.02m);
}