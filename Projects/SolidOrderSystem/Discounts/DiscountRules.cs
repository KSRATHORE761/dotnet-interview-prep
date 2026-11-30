namespace SolidOrderSystem.Discounts;

public interface IDiscountRule
{
    string CustomerType{get;}
    decimal Apply(decimal amount);
}

public class RegularDiscount: IDiscountRule
{
    public string CustomerType => "Regular";
    public decimal Apply(decimal amount) => amount * 0.05m;
}
public class PremiumDiscount : IDiscountRule
{
    public string CustomerType => "Premium";

    public decimal Apply(decimal amount) => amount * 0.10m;
}
public class VipDiscount: IDiscountRule
{
    public string CustomerType => "VIP";
    public decimal Apply(decimal amount) => amount * 0.20m;
}
public class DiscountCalculator
{
    private readonly IEnumerable<IDiscountRule> _rules;
    public DiscountCalculator(IEnumerable<IDiscountRule> rules)
    {
        _rules = rules;
    }
    public decimal Calcuate(string customerType, decimal amount) => _rules.FirstOrDefault(r => r.CustomerType == customerType)?.Apply(amount) ?? 0;
}