public class PriceLogger(string tag = "Log")
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e) =>
        Console.WriteLine($"[{tag}] {e.Symbol} {e.OldPrice:F2} -> {e.NewPrice:F2}");
}