namespace SingletonPractice;

public sealed class BadAppConfig
{
    private static BadAppConfig? _instance;
    // BUG: Multiple threads can observe _instance as null and create separate instances
    public static BadAppConfig Instance => _instance ??= new BadAppConfig();
    // BUG: Public constructor allows external callers to instantiate directly
    public BadAppConfig()
    {
        Thread.SpinWait(50_000);
    }
    public string Environment { get; } = "Production";
}