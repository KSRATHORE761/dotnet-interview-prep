namespace StrategyPractice;
public class GoodCheckout
{
    private readonly Dictionary<string, IPaymentStrategy> _strategies = new(StringComparer.OrdinalIgnoreCase);
    public GoodCheckout(IEnumerable<IPaymentStrategy> strategies)
    {
        foreach(var strategy in strategies)
        {
            if(!_strategies.TryAdd(strategy.Method, strategy))
            {
                throw new InvalidOperationException($"Duplicate payment method: {strategy.Method}");
            }
        }
    }   
    public PaymentResult Pay(string method, decimal amount)
    {
        if(!_strategies.TryGetValue(method, out var strategy))
        {
            throw new NotSupportedException($"Unsupported method: {method}");
        }
        return strategy.Pay(amount);
    }
}