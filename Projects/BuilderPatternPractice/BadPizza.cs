namespace BuilderPatternPractice;

public sealed class BadPizza
{
    public string Size{get;}
    public string Crust{get;}
    public IReadOnlyList<string> Toppings{get;}
    public bool ExtraCheese{get;}

    public BadPizza(string size): this(size, "regular", [], false){}
    public BadPizza(string size, string crust): this(size, crust, [], false){}

    // Hard to read at call sites: positional booleans and strings get mixed up easily
    public BadPizza(string size, string crust, IReadOnlyList<string> toppings, bool extraCheese)
    {
        if (string.IsNullOrWhiteSpace(size))
            throw new ArgumentException("Size is required.", nameof(size));
        Size = size;
        Crust = crust;
        Toppings = toppings;
        ExtraCheese = extraCheese;
    }
    public override string ToString() =>
        $"Size: {Size}, Crust: {Crust}, ExtraCheese: {ExtraCheese}, Toppings: [{string.Join(", ", Toppings)}]";

}