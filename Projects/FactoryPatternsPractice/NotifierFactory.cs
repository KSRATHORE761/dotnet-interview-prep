namespace FactoryPatternsPractice;
public static class NotifierFactory
{public static INotifier Create(string channel) => channel.ToLowerInvariant() switch
    {
        "email" => new EmailNotifier(),
        "sms" => new SmsNotifier(),
        _ => throw new ArgumentException($"Unknown channel: {channel}")
    };
    
}