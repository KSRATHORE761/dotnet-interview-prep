using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// FIX: Register authentication and configure the Cookie scheme handler
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie();
builder.Services.AddAuthorization();
var app = builder.Build();

// STEP 1 and 2: timing middleware
// ---------------------------------------------------------------

app.Use(async(context, next) =>
{
    Console.WriteLine("Executing Timming Middleware");
    var sw = Stopwatch.StartNew();

    // STEP 2: add ?stop=1 to any URL to skip "next". Nothing after this runs.
    // (You can also comment out the "await next(context);" line below to see the same effect.)

    if (context.Request.Query.ContainsKey("stop"))
    {
        await context.Response.WriteAsync("Stopped by timing middleware. Later middleware and the endpoint never ran.");
        Console.WriteLine($"[timing] {context.Request.Path} short-circuited");
        return;
    }
    await next(context);
    sw.Stop();
    Console.WriteLine($"[timming]{context.Request.Method} {context.Request.Path} took {sw.ElapsedMilliseconds} ms (status {context.Response.StatusCode})");
});
// ---------------------------------------------------------------
// STEP 4: custom middleware that sets a response header
// ---

app.Use(async(context, next) =>
{
    var requestId = Guid.NewGuid().ToString();
    Console.WriteLine($"[Request Id] = {requestId}");
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["x-Requested-Id"] = requestId;
        return Task.CompletedTask;
    });
    await next(context);
});

// STEP 3: authentication / authorization order
// The two "who am I" middleware show what each position can see.
// ---------------------------------------------------------------
app.Use(async(context, next) =>
{
    Console.WriteLine($"[before auth] {context.Request.Path} IsAuthenticated = {context.User.Identity?.IsAuthenticated}");
    await next(context);
});
app.UseAuthentication(); // CORRECT ORDER: authentication first...

app.Use(async (context, next) =>
{
    Console.WriteLine($"[after auth] {context.Request.Path} IsAuthenticated = {context.User.Identity?.IsAuthenticated}");
    await next(context);
});

app.UseAuthorization(); // ...then authorization.
// To try the WRONG order: move app.UseAuthorization() above app.UseAuthentication().
 
// ---------------------------------------------------------------
// Endpoints
// ---------------------------------------------------------------

app.MapGet("/", () => "Hello. try /login, /secure and /whoami");
app.MapGet("/login", async(HttpContext context) =>
{
 var identity = new ClaimsIdentity(
        new[] { new Claim(ClaimTypes.Name, "demo") },
        CookieAuthenticationDefaults.AuthenticationScheme);
 
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity));
 
    return "Logged in as demo (a cookie was set).";   
});
app.MapGet("/whoami",(HttpContext context) =>
 $"User: {context.User.Identity?.Name ?? "(anonymous)"}, authenticated: {context.User.Identity?.IsAuthenticated}");

app.MapGet("/secure", (HttpContext context) =>
    $"Secret data for {context.User.Identity?.Name}")
    .RequireAuthorization();

app.Run();
