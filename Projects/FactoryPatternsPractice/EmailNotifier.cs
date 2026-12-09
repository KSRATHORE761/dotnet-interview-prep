namespace FactoryPatternsPractice;

public sealed class EmailNotifier : INotifier
{
    public void Send(string message) => Console.WriteLine($"Email : {message}");
}