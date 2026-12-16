public record PriceChangedEventArgs(string Symbol, decimal OldPrice, decimal NewPrice)
{
    public bool IsFirstPrice => OldPrice ==0;
    public decimal ChangePercent => IsFirstPrice ? 0 : Math.Round((NewPrice - OldPrice)/OldPrice * 100,2);
}