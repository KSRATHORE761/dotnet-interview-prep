namespace FactoryPatternsPractice;

public sealed class BadAlertService
{
    public void Alert(string channel, string message)
    {
        INotifier notifier = channel switch
        {
            "email" => new EmailNotifier(),
            "sms" => new SmsNotifier(),
            _ => throw new ArgumentException($"Unknown channel: {channel}")
        };
        notifier.Send(message);
    }
}