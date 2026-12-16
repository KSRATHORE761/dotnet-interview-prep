public class EmailAlert(decimal thresholdPercent)
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e)
    {
        // Only alert on big moves, and skip the very first price
        if (e.IsFirstPrice || Math.Abs(e.ChangePercent) < thresholdPercent) return;

        Console.WriteLine(
            $"[Email] ALERT: {e.Symbol} moved {e.ChangePercent:+0.##;-0.##}% ({e.OldPrice:F2} -> {e.NewPrice:F2})");
    }
}