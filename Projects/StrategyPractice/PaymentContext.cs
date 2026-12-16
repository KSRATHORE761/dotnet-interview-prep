namespace StrategyPractice;
// ---------- CONTEXT B: textbook version (holds one strategy) ----------
public class PaymentContext(IPaymentStrategy strategy)
{
    private IPaymentStrategy _strategy = strategy;

    public void SetStrategy(IPaymentStrategy strategy) => _strategy = strategy;

    public PaymentResult Execute(decimal amount) => _strategy.Pay(amount);
}