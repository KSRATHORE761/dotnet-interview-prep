using BuilderPatternPractice;

public sealed class Pizza
{
    public string Size{get; init;} = "medium";
    public string Crust{get; init;} = "regular";
    public IReadOnlyList<string> Toppings{get; init;} = [];
    public bool ExtraCheese{get; init;}

    public override string ToString() =>
        $"Size: {Size}, Crust: {Crust}, ExtraCheese: {ExtraCheese}, Toppings: [{string.Join(", ", Toppings)}]";
}