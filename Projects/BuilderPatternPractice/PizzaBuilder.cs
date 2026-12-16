using BuilderPatternPractice;
public sealed class PizzaBuilder
{
    private string _size = "medium";
    private string _crust = "regular";
    private readonly List<string> _toppings = [];
    private bool _extraCheese;

    public PizzaBuilder Size(string size)
    {
        _size = size;
        return this;
    }
    public PizzaBuilder Crust(string crust)
    {
        _crust = crust;
        return this;
    }
    public PizzaBuilder AddTopping(string topping)
    {
        if (string.IsNullOrWhiteSpace(topping))
            throw new ArgumentException("Topping cannot be empty.", nameof(topping));

        _toppings.Add(topping);
        return this;
    }

    public PizzaBuilder ExtraCheese(bool enabled = true)
    {
        _extraCheese = enabled;
        return this;
    }
    public Pizza Build()
    {
        if(_toppings.Count == 0)
        {
            throw new InvalidOperationException("Add at least one topping");
        }
        return new Pizza
        {
            Size = _size,
            Crust = _crust,
            Toppings = [.._toppings],
            ExtraCheese = _extraCheese
        };
    }
}