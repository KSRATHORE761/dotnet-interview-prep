

using SingletonPractice;

for (int round =1; round <= 10; round++)
{
    BadAppConfig[] instances = new BadAppConfig[10];
    Parallel.For(0, instances.Length, i =>
    {
        instances[i] = BadAppConfig.Instance;
    });

    int count = instances.Distinct().Count();
    Console.WriteLine($"Round {round:D2}: {count} instance(s)");
}

Console.WriteLine("\n--- SafeAppConfig (Lazy<T>) ---");

for(int round = 1; round <= 10; round++)
{
    SafeAppConfig[] instances = new SafeAppConfig[10];
    Parallel.For(0, instances.Length, i =>
    {
        instances[i] = SafeAppConfig.Instance;
    });
    int count = instances.Distinct().Count();
    Console.WriteLine($"Round {round:D2}: {count} instance(s)");
}

Console.WriteLine("\n--- StaticFieldAppConfig (Static Initializer) ---");
for (int round = 1; round <= 10; round++)
{
    StaticFieldAppConfig[] instances = new StaticFieldAppConfig[10];
    Parallel.For(0, instances.Length, i => instances[i] = StaticFieldAppConfig.Instance);
    Console.WriteLine($"Round {round:D2}: {instances.Distinct().Count()} instance(s)");
}

Console.WriteLine("\n--- DoubleCheckAppConfig (lock + volatile) ---");
for (int round = 1; round <= 10; round++)
{
    DoubleCheckAppConfig[] instances = new DoubleCheckAppConfig[10];
    Parallel.For(0, instances.Length, i => instances[i] = DoubleCheckAppConfig.Instance);
    Console.WriteLine($"Round {round:D2}: {instances.Distinct().Count()} instance(s)");
}