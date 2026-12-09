namespace FactoryPatternsPractice;

public sealed class SmsNotificationCreator : NotificationCreator
{
    protected override INotifier CreateNotifier() => new SmsNotifier();
}