namespace FactoryPatternsPractice; 

public abstract class NotificationCreator
{
    // Factory Method: subclasses decide which INotifier to instantiate
    protected abstract INotifier CreateNotifier();
    public void Notify(string message)
    {
        INotifier notifier = CreateNotifier();
        notifier.Send(message);
    }
}