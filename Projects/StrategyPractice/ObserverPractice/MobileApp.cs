public class MobileApp(string user)
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e)
    {
        var change = e.IsFirstPrice ? "first price" : $"{e.ChangePercent:+0.##;-0.##}%";
        Console.WriteLine($"[Mobile:{user}] {e.Symbol}: {e.NewPrice:F2} ({change})");
    }
}