namespace SingletonPractice;

public sealed class SafeAppConfig
{
    private static readonly Lazy<SafeAppConfig> _lazy = new Lazy<SafeAppConfig>(() => new SafeAppConfig());
    public static SafeAppConfig Instance => _lazy.Value;
    private SafeAppConfig()
    {
        Thread.SpinWait(50_000);
    }
    public string Environment { get; } = "Production";
}