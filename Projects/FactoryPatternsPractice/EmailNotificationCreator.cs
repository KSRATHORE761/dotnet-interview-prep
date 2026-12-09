namespace FactoryPatternsPractice;
public sealed class EmailNotificationCreator: NotificationCreator
{
    protected override INotifier CreateNotifier() => new EmailNotifier();
}