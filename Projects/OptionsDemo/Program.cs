using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOptions<GreetingsOptions>()
.Bind(builder.Configuration.GetSection("Greetings"))
.Validate(options => !string.IsNullOrWhiteSpace(options.Message), "Greeting: Message is required")
.Validate(options => options.Repeat is > 0 and <= 10, "Greeting:Repeat must be between 1 and 10")
.ValidateOnStart();

var app = builder.Build();

// Prints a line whenever the configuration file changes (only IOptionsMonitor supports this).
app.Services.GetRequiredService<IOptionsMonitor<GreetingsOptions>>().OnChange(o => Console.WriteLine($"[Monitor] settings changed: Message = {o.Message}, Repeat = {o.Repeat}"));
app.MapGet("/", (
    IOptions<GreetingsOptions> options,
    IOptionsSnapshot<GreetingsOptions> snapshot,
    IOptionsMonitor<GreetingsOptions> monitor) =>
{
    return new
    {
        IOptions        = options.Value.Message,         // read once, cached
        IOptionsSnapshot = snapshot.Value.Message,       // recomputed for each request
        IOptionsMonitor = monitor.CurrentValue.Message   // always current
    };
});

app.Run();

public class GreetingsOptions
{
    public string Message { get; set; }
    public int Repeat { get; set; }
}