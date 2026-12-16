public class BadStockTicker
{
    public void UpdatePrice(string symbol, decimal price)
    {
        // The publisher knows every subscriber and how to call each one
        Console.WriteLine($"[Mobile] {symbol} is now {price:F2}");
        Console.WriteLine($"[Email] {symbol} is now {price:F2}");

        // Adding SMS, a logger, or a dashboard means EDITING this class.
        // Removing one for a single user is impossible without more flags.

    }
}