using FactoryPatternsPractice;

Console.WriteLine("--- BadAlertService ---");
BadAlertService service = new();
service.Alert("email", "Deployment succeeded");
service.Alert("sms", "High CPU alert");

Console.WriteLine("\n--- Classic Factory Method ---");
NotificationCreator emailCreator = new EmailNotificationCreator();
emailCreator.Notify("Deployment succeeded");

NotificationCreator smsCreator = new SmsNotificationCreator();
smsCreator.Notify("High CPU alert");

Console.WriteLine("\n--- Simple Factory ---");
INotifier emailNotifier = NotifierFactory.Create("email");
emailNotifier.Send("Deployment succeeded");

INotifier smsNotifier = NotifierFactory.Create("sms");
smsNotifier.Send("High CPU alert");