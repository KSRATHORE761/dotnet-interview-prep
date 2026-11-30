using Microsoft.Extensions.DependencyInjection;
using SolidOrderSystem.Discounts;
using SolidOrderSystem.Domain;
using SolidOrderSystem.Repositories;
using SolidOrderSystem.Services;
using SolidOrderSystem.Warehouse;

var services = new ServiceCollection();

//SRP & DIP : core Services
services.AddTransient<OrderValidator>();
services.AddTransient<IEmailSender, ConsoleEmailSender>();
services.AddScoped<OrderService>();
services.AddScoped<OrderAuditService>();

// ISP: Shared repository instance exposed via segregated interfaces
services.AddSingleton<InMemoryOrderRepository>();
services.AddSingleton<IReadOrderRepository>(sp =>sp.GetRequiredService<InMemoryOrderRepository>());
services.AddSingleton<IWriteOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());

// OCP: Multiple implementations injected as IEnumerable<IDiscountRule>
services.AddSingleton<IDiscountRule, RegularDiscount>();
services.AddSingleton<IDiscountRule, PremiumDiscount>();
services.AddSingleton<IDiscountRule, VipDiscount>();
services.AddSingleton<DiscountCalculator>();

// ISP: Swap RobotPacker with HumanPacker anytime without touching OrderService
services.AddTransient<IOrderPacker, RobotPacker>();

var provider = services.BuildServiceProvider();

// Run workflow inside a DI scope
using var scope = provider.CreateScope();
var orderService = scope.ServiceProvider.GetRequiredService<OrderService>();
var auditService = scope.ServiceProvider.GetRequiredService<OrderAuditService>();

var physicalOrder = new PhysicalOrder
{
    CustomerEmail = "rahul@example.com",
    Items = new List<string> { "Mechanical Keyboard", "Mouse" },
    Total = 100m,
    ShippingAddress = "Jaipur, Rajasthan"
};

var digitalOrder = new DigitalOrder
{
    CustomerEmail = "anita@example.com",
    Items = new List<string> { "C# Architecture E-Book" },
    Total = 50m,
    DownloadUrl = "https://example.com"
};

orderService.PlaceOrder(physicalOrder, "VIP");
Console.WriteLine();
orderService.PlaceOrder(digitalOrder, "Regular");

auditService.PrintSummary();