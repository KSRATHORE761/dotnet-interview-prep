# Dependency Injection (DI) in ASP.NET Core

## 1. What Is Dependency Injection?

**Dependency Injection (DI) is a design technique in which a class receives the objects it depends on from an external source instead of creating those objects itself.**

DI promotes:
- **Loose coupling:** Depend on abstractions rather than concrete implementations where practical.
- **Testability:** Replace real dependencies with fakes or mocks in tests.
- **Maintainability:** Change implementations with fewer changes to consuming classes.
- **Centralized object creation:** Configure how dependencies are created and managed.

### DI vs. IoC

- **Inversion of Control (IoC)** is the broader principle of transferring control over a responsibility, such as object creation, to an external mechanism.
- **Dependency Injection (DI)** is a technique for implementing IoC by supplying dependencies to a class.

### Without DI

```csharp
public class EmailService
{
    public void SendEmail(string message) => Console.WriteLine(message);
}

public class OrderService
{
    private readonly EmailService _emailService;

    public OrderService()
    {
        _emailService = new EmailService();
    }
}
```

`OrderService` creates `EmailService` directly. This couples the classes and makes replacing or testing the email implementation harder.

### With DI

```csharp
public interface IEmailService
{
    void SendEmail(string message);
}

public class EmailService : IEmailService
{
    public void SendEmail(string message) => Console.WriteLine(message);
}

public class OrderService
{
    private readonly IEmailService _emailService;

    public OrderService(IEmailService emailService)
    {
        _emailService = emailService;
    }
}
```

`OrderService` receives its dependency through the constructor. It does not need to know which concrete implementation is supplied.

## 2. Types of Dependency Injection

| Type | How it works | Typical use |
|---|---|---|
| Constructor injection | Dependencies are passed through a constructor. | **Preferred for required dependencies.** |
| Method injection | A dependency is passed as a method parameter. | Useful for one operation; ASP.NET Core supports action method injection with `[FromServices]`. |
| Property injection | A dependency is assigned through a property. | The default ASP.NET Core container does not automatically populate arbitrary properties. Usually avoid for required dependencies. |

Constructor injection is generally preferred because required dependencies are explicit and the object cannot be constructed without them.

## 3. The Built-in ASP.NET Core DI Container

ASP.NET Core includes a built-in DI container. Register services in `Program.cs`, then request them through constructors or supported framework injection points.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<OrderService>();

var app = builder.Build();
```

These registrations mean:
- When `IEmailService` is requested, use `EmailService`.
- `IEmailService` and `OrderService` use the scoped lifetime.
- The container creates and supplies the dependencies when needed.

A controller can receive a service through constructor injection:

```csharp
[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orderService;

    public OrdersController(OrderService orderService)
    {
        _orderService = orderService;
    }
}
```

In a real application, register MVC services (for example, `builder.Services.AddControllers()`) and map controllers (for example, `app.MapControllers()`).

## 4. Service Registration Methods

| Registration | Meaning |
|---|---|
| `AddTransient<TService, TImplementation>()` | A new instance is created each time the service is resolved. |
| `AddScoped<TService, TImplementation>()` | One instance per scope; typically one per HTTP request scope in a web application. |
| `AddSingleton<TService, TImplementation>()` | One instance for the lifetime of the root service provider/application. |

Example:

```csharp
builder.Services.AddTransient<IFormatter, Formatter>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<ICache, MemoryCacheService>();
```

You can also register concrete classes without an interface mapping:

```csharp
builder.Services.AddTransient<Formatter>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton<MemoryCacheService>();
```

## 5. Transient vs. Scoped vs. Singleton

### Transient
- A new instance is created each time the service is resolved from the container.
- Useful for lightweight, stateless services.
- Multiple resolutions can return different instances.
- A transient injected into a singleton may effectively live as long as that singleton retains it.

```csharp
builder.Services.AddTransient<IMessageFormatter, MessageFormatter>();
```

### Scoped
- One instance is created per scope.
- In a typical ASP.NET Core web request, the request has its own scope.
- Repeated resolutions of the same scoped service within one scope return the same instance.
- Common for request-oriented services and Entity Framework Core `DbContext`.

```csharp
builder.Services.AddScoped<IOrderService, OrderService>();
```

`AddDbContext<TContext>()` registers a `DbContext` as scoped by default.

### Singleton
- One instance is shared for the lifetime of the root service provider.
- Useful for shared, thread-safe services such as caches or immutable helpers.
- Must be designed for concurrent access when multiple requests or threads can use it.
- Should not directly capture scoped dependencies.

```csharp
builder.Services.AddSingleton<ICache, MemoryCacheService>();
```

### Quick comparison

| Feature | Transient | Scoped | Singleton |
|---|---|---|---|
| Instance lifetime | Each resolution | Each scope | Root provider/application lifetime |
| Same instance on repeated resolution in one scope? | Usually no | Yes | Yes |
| Common example | Stateless formatter | Request service, `DbContext` | Shared cache |
| Main caution | Unnecessary creation/retention of disposable instances | Must stay within its scope | Thread safety and captured dependencies |

**Important:** Lifetime describes how the container manages instances. It does not automatically make a service thread-safe. An instance explicitly supplied to the container may also have different ownership/disposal behavior from an instance created by the container.

## 6. What Is a Scope?

A **scope** is a boundary within which scoped services share their instances.

ASP.NET Core normally creates a scope for each HTTP request. Scoped services created by the container are disposed of when their scope ends.

A scope can also be created manually:

```csharp
using var scope = serviceProvider.CreateScope();

var orderService =
    scope.ServiceProvider.GetRequiredService<IOrderService>();
```

Prefer constructor injection for normal application dependencies. Manual scopes are useful for specific cases such as background processing.

## 7. Captive Dependencies

A **captive dependency** occurs when a longer-lived service captures a shorter-lived dependency and retains it beyond the dependency's intended lifetime.

### Example: singleton depending on scoped

```csharp
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddSingleton<OrderManager>();

public class OrderManager
{
    private readonly IOrderRepository _repository;

    public OrderManager(IOrderRepository repository)
    {
        _repository = repository;
    }
}
```

This is a lifetime mismatch: the singleton may retain the scoped repository beyond its intended scope. With scope validation enabled, the container can throw an exception when this is detected.

### How to fix it

1. Make the consumer scoped if that matches its responsibility.
2. If a singleton or background service must perform scoped work, inject `IServiceScopeFactory` and create a scope for each unit of work.
3. Do not change a dependency to singleton just to silence an error unless its state, dependencies, and thread safety make that correct.

### Is a transient inside a singleton always wrong?

No. The container can inject a transient into a singleton, but the singleton retains that particular instance as long as it retains the reference. It is not recreated on each use of the singleton. Check that this behavior is intended and that concurrent access is safe.

## 8. Using Scoped Services in `BackgroundService`

Hosted services such as `BackgroundService` are long-lived. The framework does not create a request scope for each execution of a hosted service. If a worker needs a scoped service, create a scope for each unit of work.

```csharp
public sealed class OrderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderWorker> _logger;

    public OrderWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<OrderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<IOrderProcessor>();

                await processor.ProcessPendingOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing pending orders.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
```

Key points:
- Inject `IServiceScopeFactory` into the long-lived worker.
- Create a scope for each unit of work.
- Resolve scoped dependencies from that scope.
- Dispose the scope when the work finishes.
- Pass the cancellation token to asynchronous operations.
- Handle errors intentionally; production workers may also need retries and backoff.

Use `CreateAsyncScope()` when scoped services may implement asynchronous disposal. `CreateScope()` is also available for synchronous disposal scenarios.

## 9. Disposal and Resource Management

The container disposes container-created services according to their lifetime and scope:

- **Transient:** Disposable instances resolved from a scope are tracked for disposal by that scope. Disposable transients resolved from the root provider can remain tracked until the root provider is disposed.
- **Scoped:** Disposed when their scope is disposed.
- **Singleton:** Disposed when the root service provider is disposed, normally at application shutdown.

Best practices:
- Do not manually dispose a service owned by the DI container.
- Dispose scopes that your code creates.
- Use `IDisposable` or `IAsyncDisposable` when a service owns resources requiring cleanup.
- Be careful with `AddSingleton(instance)`: the instance was created outside the container, so ownership and disposal expectations differ from container-created instances.
- Avoid resolving scoped services from the root provider.

## 10. Constructor Injection vs. Service Locator

### Preferred: constructor injection

```csharp
public class PaymentService
{
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(ILogger<PaymentService> logger)
    {
        _logger = logger;
    }
}
```

The dependency is explicit, easy to discover, and straightforward to replace in a unit test.

### Usually avoid: service locator

```csharp
public class PaymentService
{
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IServiceProvider provider)
    {
        _logger = provider.GetRequiredService<ILogger<PaymentService>>();
    }
}
```

The dependency is hidden inside the class, making the class harder to understand and test. Use `IServiceProvider` or explicit scopes only when there is a genuine infrastructure need, not as the default replacement for constructor injection.

## 11. Common Mistakes

1. **Wrong lifetime:** For example, a singleton captures a scoped service.
2. **Resolving scoped services from the root provider:** This can cause incorrect lifetime behavior or scope-validation exceptions.
3. **Assuming scoped means one instance per user:** It means one instance per scope, usually one HTTP request—not one instance across all requests from the same user.
4. **Assuming singleton means thread-safe:** Mutable state still needs safe concurrent access.
5. **Creating dependencies with `new` throughout application code:** This bypasses container configuration and makes replacement/testing harder.
6. **Using `IServiceProvider` everywhere:** This hides dependencies and can become the service-locator pattern.
7. **Injecting a scoped `DbContext` into a singleton:** Keep the work scoped or create a scope for each operation.
8. **Forgetting disposal:** Manually created scopes and owned resources need cleanup.
9. **Using property injection for required dependencies:** The default container does not automatically populate arbitrary properties.
10. **Making everything singleton for performance:** Choose lifetimes based on state, usage, and resource ownership.

## 12. Advanced Topics to Know

These are useful follow-up topics after mastering the fundamentals:

- **Open generic registrations:** Register a generic service definition such as `IRepository<T>` for multiple closed generic types.
- **Keyed services:** Register multiple implementations of the same service type under different keys; available in modern .NET DI.
- **Options pattern:** Use `IOptions<T>`, `IOptionsSnapshot<T>`, or `IOptionsMonitor<T>` to access configuration.
- **Decorators:** Wrap a service with additional behavior such as logging or caching. The built-in container does not provide a universal automatic decorator feature by itself.
- **Third-party containers:** Some applications use containers with additional features; understand the built-in container before introducing one.

## 13. Interview Questions and Answers

### Q1. What is Dependency Injection?
A technique in which a class receives its dependencies from an external source instead of creating them itself. It reduces coupling and improves testability.

### Q2. What is the difference between DI and IoC?
IoC is the broader principle of transferring control to an external mechanism. DI is one technique for implementing IoC by supplying dependencies to a class.

### Q3. What are the three service lifetimes?
- Transient: a new instance per resolution.
- Scoped: one instance per scope.
- Singleton: one instance per root service provider/application lifetime.

### Q4. What is the default lifetime of `AddDbContext<TContext>()`?
Scoped.

### Q5. Why should a singleton not directly depend on a scoped service?
It can retain the scoped instance beyond its intended scope, causing incorrect lifetime behavior. Scope validation can detect this.

### Q6. Can a transient service be injected into a singleton?
Yes, but the singleton retains the injected instance. It is not recreated every time the singleton uses it. Ensure that behavior and thread safety are appropriate.

### Q7. How can a `BackgroundService` use a scoped service?
Inject `IServiceScopeFactory`, create a scope for each unit of work, resolve the service from that scope, and dispose the scope when the work finishes.

### Q8. Is a scoped service shared across all users?
No. It is shared within one scope. In a typical web application, each HTTP request has its own scope.

### Q9. Does singleton registration make a service thread-safe?
No. Singleton instances can be accessed concurrently, so mutable state must be protected or designed for concurrent use.

### Q10. What is constructor injection?
Passing dependencies as constructor parameters. It makes required dependencies explicit and is generally preferred for application services.

### Q11. What if a required dependency is not registered?
The container usually throws an exception when it tries to construct the dependent service because it cannot resolve the required service type.

### Q12. Should application code manually dispose a DI-managed service?
Usually not. The container manages disposal for instances it creates. Dispose manually created scopes and resources your code owns.

### Q13. What is the service-locator anti-pattern?
A class requests a general service provider and looks up dependencies internally, hiding what it needs. Constructor injection is generally clearer.

### Q14. Does the default ASP.NET Core container automatically support property injection?
No. It supports constructor injection and framework-supported method injection points, but does not automatically populate arbitrary properties.

### Q15. How would you unit test a service that uses DI?
Depend on an interface, then supply a fake or mock implementation in the test. Test the service behavior without requiring the real external dependency.

## 14. Practical Exercises

1. Create `IEmailService`, `EmailService`, and `OrderService`. Register them and verify constructor injection.
2. Register a simple service as transient, scoped, and singleton in separate runs. Resolve it twice in one scope and compare object references.
3. Create two scopes and verify that a scoped service is shared within one scope but differs between scopes.
4. Try injecting a scoped service into a singleton with scope validation enabled. Observe the error and correct the design.
5. Create a `BackgroundService` that resolves a scoped processor inside a scope and passes a cancellation token.
6. Write a unit test for `OrderService` using a fake `IEmailService`.

## 15. Quick Revision Sheet

| Concept | Remember |
|---|---|
| Dependency Injection | A class receives dependencies instead of constructing them itself. |
| IoC | Broader principle; DI is one way to implement it. |
| Constructor injection | Preferred for required dependencies. |
| Transient | New instance per resolution. |
| Scoped | One instance per scope; usually per HTTP request in web apps. |
| Singleton | One instance per root provider/application lifetime. |
| Captive dependency | A long-lived service retains a shorter-lived dependency. |
| `IServiceScopeFactory` | Creates scopes for work outside a normal request, such as a background worker. |
| `AddDbContext` | Scoped by default. |
| Disposal | The container disposes container-created services according to scope/lifetime. |
| Thread safety | Particularly important for singleton services. |
| Service locator | Usually avoid hiding dependencies behind `IServiceProvider`. |

## Final Interview Summary

**Dependency Injection is a technique for supplying a class with its dependencies from outside the class. In ASP.NET Core, services are registered in the built-in DI container and injected through constructors or supported framework injection points. The three main lifetimes are Transient, Scoped, and Singleton. Correct lifetime selection matters for request isolation, resource disposal, and thread safety. Avoid captive dependencies, and create explicit scopes when background services need scoped dependencies.**
