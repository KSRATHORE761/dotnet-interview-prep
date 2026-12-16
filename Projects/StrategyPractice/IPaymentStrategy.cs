namespace StrategyPractice;

public interface IPaymentStrategy
{
    string Method{get;} // Key used to select this strategy
    PaymentResult Pay(decimal amount);
}