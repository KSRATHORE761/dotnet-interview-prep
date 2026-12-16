namespace StrategyPractice;
public record PaymentResult(string Method, decimal Amount, decimal Fee)
{
    public decimal Total => Amount + Fee;
}