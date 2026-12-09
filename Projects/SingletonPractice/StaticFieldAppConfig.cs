namespace SingletonPractice;
 public sealed class StaticFieldAppConfig
{
    // CLR guarantees this static initializer runs once in a thread-safe way
    private static readonly StaticFieldAppConfig _instance = new();
    public static StaticFieldAppConfig Instance => _instance;

    private StaticFieldAppConfig()
    {
        Thread.SpinWait(50_000);
    }

    public string Environment { get; } = "Production";
}