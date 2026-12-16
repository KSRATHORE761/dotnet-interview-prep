using BuilderPatternPractice;

Console.WriteLine("--- Bad Code (Telescoping Constructor) ---");
BadPizza legacyPizza = new("large", "thin", ["Olives"], true);
Console.WriteLine(legacyPizza);

Console.WriteLine("\n--- Good Code (Fluent Builder) ---");
PizzaBuilder builder = new();

Pizza customPizza = builder
    .Size("large")
    .Crust("thin")
    .AddTopping("Olives")
    .ExtraCheese()
    .Build();

Console.WriteLine("First pizza:  " + customPizza);

// Reusing the builder does not mutate customPizza because Build() copies _toppings
Pizza secondPizza = builder
    .AddTopping("Jalapenos")
    .ExtraCheese(false)
    .Build();

Console.WriteLine("First pizza after reuse: " + customPizza);
Console.WriteLine("Second pizza: " + secondPizza);