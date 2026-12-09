namespace FactoryPatternsPractice;

public sealed class SmsNotifier : INotifier
{
    public void Send(string message) => Console.WriteLine($"SMS : {message}");
}