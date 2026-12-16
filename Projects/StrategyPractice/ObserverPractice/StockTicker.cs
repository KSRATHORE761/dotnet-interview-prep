public class StockTicker
{
    private readonly Dictionary<string, decimal> _prices = new();

    // 'event' means outsiders can only += and -=. Only this class can raise it.
    public event EventHandler<PriceChangedEventArgs>? PriceChanged;

    public void UpdatePrice(string symbol, decimal newPrice)
    {
        _prices.TryGetValue(symbol, out var oldPrice);   // 0 if the symbol is new

        if (oldPrice == newPrice) return;                // Nothing changed: don't notify

        _prices[symbol] = newPrice;
        OnPriceChanged(new PriceChangedEventArgs(symbol, oldPrice, newPrice));
    }

    // Step 3 starts with just:  PriceChanged?.Invoke(this, e);
    // Step 6 upgrades it to this isolated version:
    protected virtual void OnPriceChanged(PriceChangedEventArgs e)
    {
        var handlers = PriceChanged;
        if (handlers is null) return;

        foreach (EventHandler<PriceChangedEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, e);
            }
            catch (Exception ex)
            {
                // One bad observer must not stop the others
                Console.WriteLine($"[Ticker] A handler failed: {ex.Message}");
            }
        }
    }
}