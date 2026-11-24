var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// --- REGISTER EXCEPTION HANDLER SERVICES ---
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();
app.UseExceptionHandler();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// --Add this endpoint first--
app.MapGet("/error", () =>
{
    throw new InvalidOperationException("Database connection string 'Server=prod-db;Password=secret' failed.");
});

app.Run();
