public class FaultyObserver
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs  e) =>
    throw new InvalidOperationException("Boom from FaultyObserver");
}