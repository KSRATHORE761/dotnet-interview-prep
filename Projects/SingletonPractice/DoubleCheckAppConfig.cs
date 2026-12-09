namespace SingletonPractice;

public sealed class DoubleCheckAppConfig
{
    private static volatile DoubleCheckAppConfig? _instance;
    private static readonly object _lock = new();

    public static DoubleCheckAppConfig Instance
    {
        get
        {
            if(_instance is null)
            {
                lock (_lock)
                {
                    if(_instance is null)
                    {
                        _instance = new DoubleCheckAppConfig();
                    }
                }
            }
            return _instance;
        }
    }
    private DoubleCheckAppConfig()
    {
        Thread.SpinWait(50_000);
    }

    public string Environment { get; } = "Production";
}