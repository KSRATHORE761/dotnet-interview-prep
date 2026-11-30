namespace SolidOrderSystem.Services;

public interface IEmailSender
{
    void Send(string to, string subject, string body);
}
public class ConsoleEmailSender: IEmailSender
{
    public void Send(string to, string subject, string body)
    {
        Console.WriteLine($"[Email] To: {to} | Subject: {subject} | Body: {body}");
    }
}