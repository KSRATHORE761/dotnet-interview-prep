using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

// Typed HttpClient + liveness/readiness health checks "Try It" demo
// (ASP.NET Core minimal API, .NET 6 or later).
//
// Setup:
//   dotnet new web -n HttpHealthDemo
//   cd HttpHealthDemo
//   (replace Program.cs with this file's content)
//   dotnet run

var builder = WebApplication.CreateBuilder(args);

// STEP 1: register a typed client. The factory manages its connections for you.
builder.Services.AddHttpClient<PageClient>(client =>
{
    client.BaseAddress = new Uri("https://example.com");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// A fake dependency we can switch on and off while the app runs.
builder.Services.AddSingleton<FakeDatabase>();

// STEP 2: two health checks with different tags.
builder.Services.AddHealthChecks()
.AddCheck(
    "self",
    () => HealthCheckResult.Healthy("The Process is running"),
    tags:new[]{"live"}
    )
    .AddCheck<DatabaseHealthCheck>(
        "database",
        tags: new[] {"Ready"}
    );


var app = builder.Build();

// Liveness: only checks tagged "live".
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check=>check.Tags.Contains("live")
});
// Readiness: only checks tagged "ready".
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapGet("/", () => "Try /fetch, /health/live, /health/ready and /toggle-db.");

// Step 1 : Call the typed client from an endpoint.
app.MapGet("/fetch", async(PageClient client, CancellationToken ct) =>
{
    var(status, length) = await client.GetHomePageAsync(ct);
    return $"Fetched the page. Status {status}, {length} characters.";
});
// Switch the fake database up or down, so you can see readiness change.
app.MapGet("/toggle-db", (FakeDatabase db) =>
{
    db.IsUp =!db.IsUp;
    return $"Database is now {(db.IsUp ? "UP" : "DOWN")}.";
});

app.Run();

// ---------------------------------------------------------------
// Typed client: one class wraps calls to one downstream service.
// 
public sealed class PageClient(HttpClient httpClient)
{
    public async Task<(int status, int Length)> GetHomePageAsync(CancellationToken ct)
    {
        using var response = await httpClient.GetAsync("/",ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync(ct);
        return ((int)response.StatusCode, body.Length);
    }
}

// ---------------------------------------------------------------
// A pretend database. It starts DOWN so readiness fails on purpose.
// ---------------------------------------------------------------
public sealed class FakeDatabase
{
    public bool IsUp{get;set;} = false;
}

public sealed class DatabaseHealthCheck(FakeDatabase db) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(db.IsUp ? HealthCheckResult.Healthy("Database is reachable")
        : HealthCheckResult.Unhealthy("Database is down(on purpose)"));
    }
}