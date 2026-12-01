# Design Patterns (C# / .NET)

**Order (most asked first):**
* **Foundations:** SOLID principles (quick recap)
* **Creational:** Singleton, Factory Method, Builder (+ Abstract Factory note)
* **Behavioral:** Strategy, Observer, Command, State, Chain of Responsibility
* **Structural:** Decorator, Adapter, Facade, Proxy

**Per pattern:** Problem → Remember This (simple analogy) → Diagram in words → Bad code → Good code → .NET equivalent → When NOT to use → Interview Q&A.

---

## Quick-Pick Table

| If you need... | Use |
|----------------|-----|
| Exactly one shared instance | Singleton |
| Hide which concrete class gets created | Factory Method |
| Build a complex object step by step | Builder |
| Swap algorithms at runtime | Strategy |
| Notify many listeners of a change | Observer |
| Turn a request into an object (undo, queue) | Command |
| Behavior changes with internal state | State |
| Pass a request along handlers that can process or stop it | Chain of Responsibility |
| Add behavior without changing/subclassing | Decorator |
| Make incompatible interfaces work together | Adapter |
| Simple front for a complex subsystem | Facade |
| Control access (lazy, cache, auth) | Proxy |

---

# PART 0: SOLID PRINCIPLES (THE FOUNDATION)

Design patterns exist to help you follow SOLID principles without over-complicating your code:

| Letter | Principle | Plain-English Meaning | C# Example |
| :--- | :--- | :--- | :--- |
| **S** | **Single Responsibility (SRP)** | A class should have **one reason to change** (one job). | Don't mix SQL queries, tax calculation, and email sending in one class. |
| **O** | **Open/Closed (OCP)** | **Open for extension, closed for modification.** Add new features by adding code, not editing working code. | Add a new `IPaymentStrategy` class instead of adding another `else if` to `Checkout`. |
| **L** | **Liskov Substitution (LSP)** | Subclasses must be usable anywhere their base class/interface is expected **without breaking behavior**. | Don't make a `ReadOnlyFile` inherit from `File` and throw `NotSupportedException` on `Save()`. |
| **I** | **Interface Segregation (ISP)** | Prefer **small, focused interfaces** over one giant interface. | Split `IWorker` into `IWorkable` and `IEatable` so robots aren't forced to implement `Eat()`. |
| **D** | **Dependency Inversion (DIP)** | Depend on **abstractions (interfaces)**, not concrete classes. | Inject `IEmailSender` into `OrderService` instead of doing `new SmtpEmailSender()`. |

---

# PART A: CREATIONAL (HOW OBJECTS ARE CREATED)

## 1. Singleton

### Problem
You need **exactly one** shared instance (e.g., configuration or an in-memory cache) with a single global access point.

### Remember This
**Analogy:** A country has only one Prime Minister's office—everyone talks to that same office rather than spinning up a new one for every phone call.

### Diagram in words
`Client → Singleton.Instance → (the one and only object)`. The constructor is `private`, so outsiders cannot call `new`.

### Bad code (not thread-safe)
```csharp
public class AppConfig
{
    private static AppConfig? _instance;
    public static AppConfig Instance => _instance ??= new AppConfig(); // Race condition: two threads can create two instances!
    public AppConfig() { } // Public constructor: anyone can still call new AppConfig()
}
```

### Good code (thread-safe & lazy)
```csharp
public sealed class AppConfig
{
    private static readonly Lazy<AppConfig> _lazy = new(() => new AppConfig());
    public static AppConfig Instance => _lazy.Value; // Thread-safe, created only when first accessed

    private AppConfig() { }
    public string Environment { get; } = "Production";
}
```

### .NET equivalent (preferred in real apps)
Let the Dependency Injection (DI) container manage the single lifetime instead of writing a `static` singleton:
```csharp
builder.Services.AddSingleton<IAppConfig, AppConfig>();
```
Also seen in: `Lazy<T>`, `IMemoryCache`, `ILoggerFactory`, and shared handlers in `IHttpClientFactory`.

### When NOT to use
* **Hidden global state:** Makes unit testing hard because tests cannot easily swap or reset it (violates DIP).
* **Mutable shared state:** If many threads write to properties on a Singleton, you will need locks and risk subtle bugs.
* **Default rule:** Prefer `builder.Services.AddSingleton<T>()` over a hand-written `Instance` property.

### Interview Q&A
**Q: How do you make a Singleton thread-safe in C#?**
A: Use `Lazy<T>`, a `static readonly` field initializer, or double-check locking with `lock` and `volatile`.

**Q: Singleton vs. static class?**
A: A static class cannot implement interfaces, inherit, or be passed as a parameter/mocked in tests. A Singleton is a real object instance, so it can implement interfaces.

**Q: Classic Singleton vs. DI Singleton?**
A: Both share one instance across the app, but DI keeps the class clean of static singleton boilerplate and makes it trivial to mock in unit tests.

---

## 2. Factory Method

### Problem
Client code calls `new ConcreteClass()` in many places. Every time you add a new type, you have to hunt down and edit all those `if/else` blocks.

### Remember This
**Analogy:** When you order a burger at a restaurant, you don't go into the kitchen to assemble it—you ask the kitchen (the factory), and it hands you the finished item behind a standard menu name.

### Diagram in words
`Creator (abstract) defines CreateProduct() → ConcreteCreatorA returns ProductA, ConcreteCreatorB returns ProductB. Creator works with IProduct without knowing the concrete class.`

### Bad code
```csharp
public class AlertService
{
    public void Alert(string channel, string msg)
    {
        INotifier notifier;
        if (channel == "email") notifier = new EmailNotifier();
        else if (channel == "sms") notifier = new SmsNotifier();
        else throw new ArgumentException("Unknown channel");

        notifier.Send(msg);
    }
}
```

### Good code (Factory Method)
```csharp
public interface INotifier { void Send(string message); }
public class EmailNotifier : INotifier { public void Send(string m) => Console.WriteLine($"Email: {m}"); }
public class SmsNotifier   : INotifier { public void Send(string m) => Console.WriteLine($"SMS: {m}"); }

public abstract class NotificationService
{
    protected abstract INotifier CreateNotifier(); // The factory method

    public void Notify(string message)
    {
        var notifier = CreateNotifier(); // Works against the interface, unaware of concrete type
        notifier.Send(message);
    }
}

public class EmailNotificationService : NotificationService
{
    protected override INotifier CreateNotifier() => new EmailNotifier();
}
public class SmsNotificationService : NotificationService
{
    protected override INotifier CreateNotifier() => new SmsNotifier();
}
```

**Simple Factory** (most common day-to-day version in C#):
```csharp
public static class NotifierFactory
{
    public static INotifier Create(string channel) => channel switch
    {
        "email" => new EmailNotifier(),
        "sms"   => new SmsNotifier(),
        _ => throw new ArgumentException($"Unknown channel: {channel}")
    };
}
```

**Modern .NET 8+ approach (Keyed Services):**
```csharp
builder.Services.AddKeyedTransient<INotifier, EmailNotifier>("email");
builder.Services.AddKeyedTransient<INotifier, SmsNotifier>("sms");

public class AlertService([FromKeyedServices("email")] INotifier notifier)
{
    public void Send(string msg) => notifier.Send(msg);
}
```

### .NET equivalent
`IHttpClientFactory`, `ILoggerFactory.CreateLogger()`, `IDbContextFactory<T>`, `Encoding.GetEncoding()`, and `Func<T>` factories in DI.

### When NOT to use
* You only have **one** implementation and no real expectation of adding others.
* A simple `new` is clear and localized. Don't create `UserFactory` just to call `new User()`.

### Interview Q&A
**Q: Factory Method vs. Abstract Factory?**
A: **Factory Method** creates *one* product using inheritance (a subclass overrides a method). **Abstract Factory** creates a *family* of related products using composition (e.g., `IGuiFactory` creating matching `IButton` + `ICheckbox` for Windows or Mac).

**Q: Factory vs. Dependency Injection?**
A: DI wires known dependencies at startup/request scope; Factories create objects **on demand at runtime**, often based on runtime input (like user choice or message type).

### Short note: Abstract Factory
Use when you must create **matching families** of objects that belong together:
```csharp
public interface IDbProviderFactory
{
    IDbConnection CreateConnection();
    IDbCommand CreateCommand();
}
```
Skip it when you only have one product type.

---

## 3. Builder

### Problem
Creating an object with many optional parameters leads to unreadable constructors (`new Pizza("large", true, false, null, true)`) or half-configured objects.

### Remember This
**Analogy:** Ordering a custom Subway sandwich—you pick the bread, cheese, veggies, and sauce step by step, and only at the end does the staff wrap it up as a finished meal (`Build()`).

### Diagram in words
`Client → Builder.SetA().SetB().SetC() → Build() → Valid, immutable Product`.

### Bad code
```csharp
var pizza = new Pizza("large", true, false, true, false, null, "thin", true); // Impossible to read!
```

### Good code
```csharp
public sealed class Pizza
{
    public string Size { get; init; } = "medium";
    public string Crust { get; init; } = "regular";
    public IReadOnlyList<string> Toppings { get; init; } = [];
    public bool ExtraCheese { get; init; }
}

public sealed class PizzaBuilder
{
    private string _size = "medium";
    private string _crust = "regular";
    private readonly List<string> _toppings = [];
    private bool _extraCheese;

    public PizzaBuilder Size(string size)    { _size = size; return this; }
    public PizzaBuilder Crust(string crust)  { _crust = crust; return this; }
    public PizzaBuilder AddTopping(string t) { _toppings.Add(t); return this; }
    public PizzaBuilder ExtraCheese()        { _extraCheese = true; return this; }

    public Pizza Build()
    {
        if (_toppings.Count == 0)
            throw new InvalidOperationException("Add at least one topping before building.");

        return new Pizza
        {
            Size = _size,
            Crust = _crust,
            Toppings = _toppings.AsReadOnly(),
            ExtraCheese = _extraCheese
        };
    }
}

var pizza = new PizzaBuilder()
    .Size("large")
    .Crust("thin")
    .AddTopping("Olives")
    .ExtraCheese()
    .Build();
```

### .NET equivalent
`WebApplication.CreateBuilder()`, `StringBuilder`, `UriBuilder`, `ConfigurationBuilder`, `SqlConnectionStringBuilder`, `DbContextOptionsBuilder`.

### When NOT to use
* Simple objects with 2–4 properties: C# **object initializers**, **`required` properties**, **named arguments**, or **`record` with `with` expressions** solve this cleanly without writing a separate builder class.

### Interview Q&A
**Q: Builder vs. Factory?**
A: A Factory creates and returns a complete object in **one step**. A Builder constructs a complex object **step by step** and validates the final combination inside `Build()`.

**Q: Why does every setter method in a Builder return `this`?**
A: To enable a **fluent interface** (method chaining like `.Size(...).Crust(...)`).

---

# PART B: BEHAVIORAL (HOW OBJECTS COMMUNICATE & ACT)

## 4. Strategy

### Problem
You have multiple algorithms or business rules for the same task (payment methods, discount rules, shipping calculators), and an `if/else` block keeps growing every time a new rule is added (OCP violation).

### Remember This
**Analogy:** Navigation apps (Google Maps)—your destination stays the same, but you can swap the routing strategy between *Fastest*, *Avoid Tolls*, or *Walking* at runtime.

### Diagram in words
`Context holds IStrategy → ConcreteStrategyA / B / C implement Execute(). Context delegates the work to whichever strategy is active.`

### Bad code
```csharp
public class Checkout
{
    public void Pay(string method, decimal amount)
    {
        if (method == "card")        { /* card logic */ }
        else if (method == "paypal") { /* paypal logic */ }
        else if (method == "upi")    { /* upi logic */ }
        // Every new payment method forces editing this class!
    }
}
```

### Good code
```csharp
public interface IPaymentStrategy
{
    string Method { get; }
    void Pay(decimal amount);
}

public class CardPayment   : IPaymentStrategy { public string Method => "card";   public void Pay(decimal a) => Console.WriteLine($"Card: {a}"); }
public class PaypalPayment : IPaymentStrategy { public string Method => "paypal"; public void Pay(decimal a) => Console.WriteLine($"PayPal: {a}"); }
public class UpiPayment    : IPaymentStrategy { public string Method => "upi";    public void Pay(decimal a) => Console.WriteLine($"UPI: {a}"); }

public class Checkout(IEnumerable<IPaymentStrategy> strategies)
{
    public void Pay(string method, decimal amount)
    {
        var strategy = strategies.FirstOrDefault(s => s.Method.Equals(method, StringComparison.OrdinalIgnoreCase))
                       ?? throw new NotSupportedException($"Unsupported method: {method}");
        strategy.Pay(amount);
    }
}
```
*Lightweight C# tip:* If a strategy has only one method and no state, a `Func<decimal, decimal>` delegate works as a mini-strategy without extra classes.

### .NET equivalent
`IComparer<T>` / `Comparison<T>` passed to `List<T>.Sort()`, `IEqualityComparer<T>` passed to `Dictionary<TKey, TValue>`, `IAuthenticationHandler`, `IPasswordHasher<TUser>`.

### When NOT to use
* Only 2 simple cases that rarely change—a clean `switch` expression is easier to read.

### Interview Q&A
**Q: Strategy vs. State (they look identical in UML)?**
A: In **Strategy**, the *caller/client* picks which algorithm to use, and strategies don't know about each other. In **State**, the *object itself* transitions automatically from one state to the next as events happen.

**Q: Which SOLID principles does Strategy uphold?**
A: **Open/Closed Principle** (add new strategies without modifying `Checkout`) and **Dependency Inversion** (`Checkout` depends on `IPaymentStrategy`).

---

## 5. Observer

### Problem
When one object's state changes, multiple other objects need to react immediately, without the publisher hardcoding references to every listener.

### Remember This
**Analogy:** Subscribing to a YouTube channel—the creator uploads a video once, and YouTube notifies all active subscribers automatically; subscribers can join or leave anytime without the creator changing anything.

### Diagram in words
`Subject maintains a list of Subscribers → when state changes, Subject fires Notify() → each Subscriber runs its handler.`

### Bad code
```csharp
public class StockTicker
{
    private readonly EmailAlert _email = new();
    private readonly Dashboard _dash = new();

    public void SetPrice(decimal price)
    {
        _email.Send(price);   // Tightly coupled to every consumer
        _dash.Refresh(price);
    }
}
```

### Good code (Idiomatic C# `event` + thread-safe invocation)
```csharp
public class StockTicker
{
    public event EventHandler<decimal>? PriceChanged;

    public void SetPrice(decimal newPrice)
    {
        // Copy delegate reference locally for thread-safe invocation
        var handler = PriceChanged;
        handler?.Invoke(this, newPrice);
    }
}

// Usage
var ticker = new StockTicker();
EventHandler<decimal> emailHandler = (_, price) => Console.WriteLine($"Email alert: {price}");

ticker.PriceChanged += emailHandler;
ticker.PriceChanged += (_, price) => Console.WriteLine($"Dashboard updated: {price}");

ticker.SetPrice(101.5m);

// Always unsubscribe long-lived publishers so subscribers can be garbage collected!
ticker.PriceChanged -= emailHandler;
```

### .NET equivalent
C# `event` / `delegate`, `INotifyPropertyChanged` (WPF/MAUI), `IObservable<T>` / `IObserver<T>` (Rx.NET), `CancellationToken.Register()`, `IChangeToken` (config reload), SignalR.

### When NOT to use
* **Cross-microservice notifications:** Observer is **in-process** (same memory space). Across microservices, use a **message broker** (RabbitMQ / Kafka / Azure Service Bus) so messages survive crashes.
* **Memory leak risk:** If a short-lived object subscribes to a long-lived Singleton event and forgets `-=`, the Singleton keeps a reference to it forever, preventing Garbage Collection.

### Interview Q&A
**Q: How can C# events cause memory leaks, and how do you fix it?**
A: The publisher holds a strong reference to every subscriber's delegate. If the publisher lives longer than the subscriber and the subscriber never unsubscribes (`-=`), the GC cannot reclaim the subscriber. Fix by unsubscribing in `Dispose()`, using weak events, or using a broker/mediator.

**Q: Observer vs. Pub/Sub?**
A: **Observer** is synchronous and in-memory—the subject directly invokes registered observers. **Pub/Sub** decouples publisher and subscriber completely through an intermediary event bus or message broker.

---

## 6. Command

### Problem
You want to wrap an action and its parameters as a standalone object so you can **queue it, log it, schedule it, or undo/redo it**.

### Remember This
**Analogy:** A waiter's order slip at a diner—the waiter writes down your order on a slip (the Command) and clips it to the kitchen rail. The kitchen executes slips in order, and if needed, the slip records exactly what happened.

### Diagram in words
`Client creates Command(receiver, args) → Invoker stores/runs Command.Execute() → Receiver performs the work. Undo() reverses it.`

### Bad code
```csharp
editor.Text += "Hello"; // Direct mutation: no audit log, no queuing, no Undo!
```

### Good code
```csharp
public interface ICommand
{
    void Execute();
    void Undo();
}

public class TextEditor { public string Text { get; set; } = ""; }

public class AppendCommand(TextEditor editor, string text) : ICommand
{
    public void Execute() => editor.Text += text;
    public void Undo()    => editor.Text = editor.Text[..^text.Length];
}

public class CommandHistory
{
    private readonly Stack<ICommand> _undoStack = new();

    public void Run(ICommand command)
    {
        command.Execute();
        _undoStack.Push(command);
    }

    public void Undo()
    {
        if (_undoStack.TryPop(out var command))
            command.Undo();
    }
}

// Usage
var editor = new TextEditor();
var history = new CommandHistory();
history.Run(new AppendCommand(editor, "Hello "));
history.Run(new AppendCommand(editor, "World"));
history.Undo(); // editor.Text is back to "Hello "
```

### .NET equivalent
**MediatR** (`IRequest<T>` + `IRequestHandler<TRequest, TResponse>`), CQRS commands, `System.Windows.Input.ICommand` (MVVM), Hangfire background jobs, `Channel<T>` work items.

### When NOT to use
* You just need a normal method call with no undo, queuing, auditing, or pipeline behaviors.

### Interview Q&A
**Q: Where do we use the Command pattern in modern ASP.NET Core backends?**
A: In **CQRS** architectures (often with **MediatR**), where each write operation (`PlaceOrderCommand`) is encapsulated as an immutable record passed through validation/logging/transaction pipeline behaviors to a dedicated handler.

**Q: Command vs. Strategy?**
A: **Command** represents *what action to perform* (often queued or undone). **Strategy** represents *how to perform an algorithm* (interchangeable implementations of the same task).

---

## 7. State

### Problem
An object behaves completely differently depending on its lifecycle stage, causing messy `if/else` or `switch(status)` checks to repeat inside every method.

### Remember This
**Analogy:** Your smartphone's power button—when the screen is *Locked*, pressing it wakes the lock screen; when *Unlocked*, pressing it sleeps the phone; when *Powered Off*, holding it boots the OS. Same button, different behavior based on current state.

### Diagram in words
`Context holds current IState → delegates actions to _state.Handle(this) → ConcreteState executes logic and moves Context to the next IState.`

### Bad code
```csharp
public class Order
{
    public string Status { get; private set; } = "New";

    public void Advance()
    {
        if (Status == "New") Status = "Paid";
        else if (Status == "Paid") Status = "Shipped";
        else if (Status == "Shipped") Status = "Delivered";
        else throw new InvalidOperationException($"Cannot advance from {Status}");
    }

    public void Cancel()
    {
        if (Status is "Shipped" or "Delivered")
            throw new InvalidOperationException("Too late to cancel!");
        Status = "Cancelled";
    }
}
```

### Good code
```csharp
public interface IOrderState
{
    string Name { get; }
    void Advance(Order order);
    void Cancel(Order order);
}

public sealed class NewState : IOrderState
{
    public string Name => "New";
    public void Advance(Order o) => o.SetState(new PaidState());
    public void Cancel(Order o)  => o.SetState(new CancelledState());
}

public sealed class PaidState : IOrderState
{
    public string Name => "Paid";
    public void Advance(Order o) => o.SetState(new ShippedState());
    public void Cancel(Order o)  => o.SetState(new CancelledState()); // Refund logic goes here
}

public sealed class ShippedState : IOrderState
{
    public string Name => "Shipped";
    public void Advance(Order o) => o.SetState(new DeliveredState());
    public void Cancel(Order o)  => throw new InvalidOperationException("Already shipped.");
}

public sealed class DeliveredState : IOrderState
{
    public string Name => "Delivered";
    public void Advance(Order o) => throw new InvalidOperationException("Already delivered.");
    public void Cancel(Order o)  => throw new InvalidOperationException("Already delivered.");
}

public sealed class CancelledState : IOrderState
{
    public string Name => "Cancelled";
    public void Advance(Order o) => throw new InvalidOperationException("Order is cancelled.");
    public void Cancel(Order o)  { /* Already cancelled (idempotent) */ }
}

public class Order
{
    private IOrderState _state = new NewState();
    public string Status => _state.Name;
    internal void SetState(IOrderState next) => _state = next;

    public void Advance() => _state.Advance(this);
    public void Cancel()  => _state.Cancel(this);
}
```

### .NET equivalent
**Stateless** library, **MassTransit Saga State Machines** (`MassTransitStateMachine<T>`), Polly `CircuitBreaker` (`Closed → Open → HalfOpen`), and C#'s compiler-generated `async/await` state machine.

### When NOT to use
* Only 2–3 states with trivial rules—a simple `enum` + `switch` expression is cleaner and avoids creating 5 extra classes.

### Interview Q&A
**Q: How does State differ from Strategy?**
A: Both use composition and polymorphism, so their class diagrams match. In **Strategy**, the client injects an algorithm and it stays fixed. In **State**, the object transitions *itself* across valid states over its lifecycle.

---

## 8. Chain of Responsibility

### Problem
A request needs to pass through a sequence of checks or handlers (e.g., Auth → Rate Limit → Validation → Handler), where any step can either handle it, enrich it, pass it along, or **stop it early (short-circuit)**.

### Remember This
**Analogy:** Customer support escalation—Tier 1 support tries to solve your ticket; if it's too complex, they pass it to Tier 2, who either resolves it or escalates it to Engineering.

### Diagram in words
`Client → Handler1 → Handler2 → Handler3. Each handler holds a reference to _next and decides whether to call _next.Handle(request) or short-circuit.`

### Bad code
```csharp
public void ProcessRequest(Request req)
{
    if (!IsAuthenticated(req)) return;
    if (IsRateLimited(req)) return;
    if (!IsValid(req)) return;
    Execute(req); // Adding/reordering steps requires editing this method every time
}
```

### Good code
```csharp
public abstract class RequestHandler
{
    private RequestHandler? _next;

    public RequestHandler SetNext(RequestHandler next)
    {
        _next = next;
        return next;
    }

    public virtual void Handle(HttpRequestContext ctx)
    {
        _next?.Handle(ctx);
    }
}

public class AuthHandler : RequestHandler
{
    public override void Handle(HttpRequestContext ctx)
    {
        if (!ctx.IsAuthenticated) { ctx.StatusCode = 401; return; } // Short-circuit!
        base.Handle(ctx);
    }
}

public class ValidationHandler : RequestHandler
{
    public override void Handle(HttpRequestContext ctx)
    {
        if (!ctx.IsValid) { ctx.StatusCode = 400; return; } // Short-circuit!
        base.Handle(ctx);
    }
}
```

### .NET equivalent
* **ASP.NET Core Middleware Pipeline** (`app.Use(...)` calling `await next()` or short-circuiting with `401`/`429`).
* **`HttpClient` `DelegatingHandler` chain** (Auth handler → Retry handler → Logging handler).
* **MediatR `IPipelineBehavior<TRequest, TResponse>`**.

### When NOT to use
* Every request must unconditionally execute all steps in a fixed order without short-circuiting—a simple list of steps or Decorator works fine.

### Interview Q&A
**Q: How does ASP.NET Core Middleware combine Chain of Responsibility and Decorator?**
A: Each middleware wraps the next `RequestDelegate` (like **Decorator**, allowing logic both *before* and *after* `await next()`), while also having the power to **short-circuit** and return a response without calling `next()` (like **Chain of Responsibility**).

---

# PART C: STRUCTURAL (HOW OBJECTS ARE COMPOSED)

## 9. Decorator

### Problem
You want to add extra responsibilities (logging, caching, metrics, retries) to a service **without modifying its source code** and without creating a combinatorial explosion of subclasses (`CachedLoggedOrderRepo`, `RetriedCachedOrderRepo`).

### Remember This
**Analogy:** Wearing winter layers—you put on a thermal shirt, then a sweater over it, then a waterproof jacket. You are still the same person underneath, but each outer layer adds warmth or rain protection.

### Diagram in words
`Client → LoggingDecorator → CachingDecorator → SqlOrderRepository`. Every layer implements `IOrderRepository` and wraps the layer inside it.

### Bad code
```csharp
public class OrderRepository
{
    public Order? Get(int id)
    {
        _logger.LogInformation("Fetching...");           // Logging mixed with SQL
        if (_cache.TryGetValue(id, out var o)) return o; // Caching mixed with SQL
        return _db.Orders.Find(id);
    }
}
```

### Good code
```csharp
public interface IOrderRepository { Order? Get(int id); }

public class SqlOrderRepository : IOrderRepository
{
    public Order? Get(int id) => new(); // Pure DB logic only
}

public class CachingOrderRepository(IOrderRepository inner, IMemoryCache cache) : IOrderRepository
{
    public Order? Get(int id) =>
        cache.GetOrCreate($"order:{id}", _ => inner.Get(id));
}

public class LoggingOrderRepository(IOrderRepository inner, ILogger<LoggingOrderRepository> logger) : IOrderRepository
{
    public Order? Get(int id)
    {
        logger.LogInformation("Fetching order {OrderId}", id);
        return inner.Get(id);
    }
}

// Wiring with Scrutor NuGet package in ASP.NET Core:
// builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
// builder.Services.Decorate<IOrderRepository, CachingOrderRepository>();
// builder.Services.Decorate<IOrderRepository, LoggingOrderRepository>();
```

### .NET equivalent
ASP.NET Core Middleware, `DelegatingHandler`, `Stream` wrappers (`new GZipStream(new BufferedStream(fileStream), ...)`), MediatR `IPipelineBehavior`, **Scrutor** `.Decorate<TInterface, TDecorator>()`.

### When NOT to use
* You only have one implementation and no need to mix-and-match cross-cutting concerns.
* **Watch the order:** Wrapping `Logging(Caching(Repo))` logs every call including cache hits; `Caching(Logging(Repo))` logs only cache misses.

### Interview Q&A
**Q: Decorator vs. Inheritance?**
A: Inheritance is static (baked at compile time) and leads to subclass explosion when combining features. Decorator composes behaviors dynamically at runtime using interfaces.

**Q: Decorator vs. Proxy?**
A: Structurally identical (both wrap an interface), but **Decorator** *adds new behavior* (logging, caching), whereas **Proxy** *controls access or lifecycle* of the underlying object (lazy loading, permission checks, remote network calls).

---

## 10. Adapter

### Problem
You want to use a third-party library or legacy class, but its method names and parameter types don't match the interface your application expects.

### Remember This
**Analogy:** A travel power plug adapter—your Indian/UK laptop charger doesn't fit into a European wall socket, so you put an adapter in between that translates the pins without changing the laptop or the wall wiring.

### Diagram in words
`YourApp → IPaymentProcessor ← StripePaymentAdapter (wraps StripeSdk) → StripeSdk`.

### Bad code
```csharp
// Domain service directly coupled to a third-party SDK's awkward signature
var gateway = new LegacyBankSdk();
int code = gateway.ExecuteTxn(amount.ToString("F2"), "INR", cardNumber);
```

### Good code
```csharp
// 1. Clean interface owned by YOUR domain
public interface IPaymentProcessor
{
    bool Charge(decimal amount, string cardNumber);
}

// 2. Third-party / legacy class you cannot modify
public class LegacyBankSdk
{
    public int ExecuteTxn(string amountText, string currency, string card) => 0;
}

// 3. Adapter translates between your interface and the legacy SDK
public class LegacyBankAdapter(LegacyBankSdk sdk) : IPaymentProcessor
{
    public bool Charge(decimal amount, string cardNumber) =>
        sdk.ExecuteTxn(amount.ToString("F2"), "INR", cardNumber) == 0;
}
```

### .NET equivalent
`StreamReader` / `StreamWriter` (adapting raw byte `Stream` to character text), `TaskCompletionSource` (adapting event/callback APIs into `Task`), `DbDataAdapter`, and typed `HttpClient` wrappers around external REST APIs.

### When NOT to use
* You own both classes—just refactor the interface directly instead of adding an adapter layer.

### Interview Q&A
**Q: Adapter vs. Facade?**
A: **Adapter** converts *one existing interface* into *another interface* so two incompatible components can work together. **Facade** creates a *brand-new, simplified interface* over a whole complex subsystem.

---

## 11. Facade

### Problem
A business operation requires calling 4–5 complex subsystem classes in a specific sequence, forcing controllers or callers to know internal implementation details.

### Remember This
**Analogy:** Turning on a home theater with one "Movie Night" button on a universal remote—behind the scenes, it turns on the TV, switches to HDMI 2, powers on the soundbar, and dims the lights.

### Diagram in words
`Controller → OrderFacade.PlaceOrder() → (InventoryService, PaymentService, ShippingService, EmailSender)`.

### Bad code
```csharp
// Controller orchestrates every low-level subsystem step directly
inventory.Reserve(order);
payment.Charge(order);
shipping.CreateLabel(order);
email.SendConfirmation(order);
```

### Good code
```csharp
public class OrderFacade(
    IInventoryService inventory,
    IPaymentService payment,
    IShippingService shipping,
    IEmailSender email)
{
    public void PlaceOrder(Order order)
    {
        inventory.Reserve(order);
        payment.Charge(order);
        shipping.CreateLabel(order);
        email.Send(order.CustomerEmail, "Confirmed", "Your order is on its way!");
    }
}

// Controller stays thin and clean:
// _orderFacade.PlaceOrder(order);
```

### .NET equivalent
Application Service layer classes, `WebApplication.CreateBuilder()`, `File.ReadAllText()` (hides `FileStream` + `StreamReader` + `Encoding`), and EF Core `DbContext` (hides connections, SQL generation, and change tracking).

### When NOT to use
* **God-class warning:** Don't let a Facade turn into a 2,000-line dumping ground containing business rules. Keep it strictly focused on coordinating subsystem calls.

### Interview Q&A
**Q: Does a Facade block callers from accessing the underlying subsystem classes directly?**
A: No—advanced callers can still access the subsystem classes directly if needed; the Facade simply offers an easy default entry point.

---

## 12. Proxy

### Problem
You need a stand-in placeholder for an object to **control access** to it—for example, deferring expensive creation until needed (lazy loading), checking permissions, or representing a remote service over the network.

### Remember This
**Analogy:** A company CEO's executive assistant—you talk to the assistant using the same calendar/meeting requests, and the assistant checks your clearance, filters spam, and only disturbs the CEO when genuinely necessary.

### Diagram in words
`Client → IReport ← Proxy → RealHeavyReport`.

### Bad code
```csharp
var report = new HeavyReport(filePath); // Loads 500 MB into RAM immediately, even if user never opens it!
```

### Good code (Virtual/Lazy Proxy + Protection Proxy)
```csharp
public interface IReport { string Read(); }

public class HeavyReport(string path) : IReport
{
    // Expensive disk/network load happens in constructor
    private readonly string _content = File.ReadAllText(path);
    public string Read() => _content;
}

// 1. Virtual (Lazy) Proxy: delays creation until Read() is actually called
public class LazyReportProxy(string path) : IReport
{
    private HeavyReport? _realReport;
    public string Read()
    {
        _realReport ??= new HeavyReport(path);
        return _realReport.Read();
    }
}

// 2. Protection Proxy: enforces authorization before delegating
public class SecureReportProxy(IReport inner, IUserContext user) : IReport
{
    public string Read() => user.IsInRole("Admin")
        ? inner.Read()
        : throw new UnauthorizedAccessException("Admin role required.");
}
```

### .NET equivalent
EF Core **lazy-loading proxies** (`UseLazyLoadingProxies()`), `Lazy<T>`, **gRPC / WCF generated client stubs** (Remote Proxy), and `DispatchProxy` / Castle DynamicProxy.

### When NOT to use
* Adds an extra layer of indirection with no lazy, security, caching, or remote-access requirement.
* In EF Core, lazy-loading proxies frequently cause accidental **N+1 database query** performance bugs.

### Interview Q&A
**Q: What are the common types of Proxy?**
A: **Virtual Proxy** (lazy initialization), **Protection Proxy** (access control/auth), **Remote Proxy** (local stub representing a remote service like gRPC), and **Smart/Caching Proxy**.

---

# PART D: PUTTING IT TOGETHER (LLD PRACTICE)

## Mini LLD Practice: Parking Lot (Thread-Safe, Applying 5 Patterns)

**Requirements:** Multiple spot sizes (`Bike`, `Car`, `Truck`), ticket issued on entry, fee calculated on exit based on pricing rules, live display board updates when spots free up.

| Requirement | Pattern Used | Class |
| :--- | :--- | :--- |
| Single shared parking lot controller | **Singleton** (or DI Singleton) | `ParkingLot` |
| Create right vehicle type from input | **Factory** | `VehicleFactory` |
| Swap hourly vs. weekend pricing rules | **Strategy** | `IPricingStrategy` |
| Update display boards when spots change | **Observer** | `FreeSpotsChanged` event |
| Coordinate entry/exit cleanly | **Facade** | `ParkingLot.Park()` / `Exit()` |

```csharp
public enum VehicleType { Bike, Car, Truck }

public abstract record Vehicle(string Plate, VehicleType Type);
public sealed record Bike(string Plate)  : Vehicle(Plate, VehicleType.Bike);
public sealed record Car(string Plate)   : Vehicle(Plate, VehicleType.Car);
public sealed record Truck(string Plate) : Vehicle(Plate, VehicleType.Truck);

// 1. Factory
public static class VehicleFactory
{
    public static Vehicle Create(VehicleType type, string plate) => type switch
    {
        VehicleType.Bike  => new Bike(plate),
        VehicleType.Car   => new Car(plate),
        VehicleType.Truck => new Truck(plate),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}

// 2. Strategy
public interface IPricingStrategy
{
    decimal Calculate(TimeSpan duration, VehicleType type);
}

public sealed class HourlyPricingStrategy : IPricingStrategy
{
    public decimal Calculate(TimeSpan duration, VehicleType type)
    {
        var hours = Math.Max(1, (decimal)Math.Ceiling(duration.TotalHours));
        var rate = type switch
        {
            VehicleType.Truck => 30m,
            VehicleType.Car   => 20m,
            _                 => 10m
        };
        return hours * rate;
    }
}

public sealed class ParkingSpot(int id, VehicleType fits)
{
    public int Id { get; } = id;
    public VehicleType Fits { get; } = fits;
    public bool IsFree { get; set; } = true;
}

public sealed record Ticket(Guid Id, Vehicle Vehicle, ParkingSpot Spot, DateTime EntryTimeUtc);

// 3. Singleton + Observer + Facade (with thread safety!)
public sealed class ParkingLot
{
    private static readonly Lazy<ParkingLot> _instance = new(() => new ParkingLot());
    public static ParkingLot Instance => _instance.Value;

    private readonly Lock _syncLock = new(); // .NET 9 System.Threading.Lock (or object _syncLock = new())
    private readonly List<ParkingSpot> _spots = [];
    private readonly Dictionary<Guid, Ticket> _activeTickets = [];
    private IPricingStrategy _pricing = new HourlyPricingStrategy();

    public event Action<int>? FreeSpotsChanged; // Observer

    private ParkingLot() { }

    public void AddSpot(ParkingSpot spot)
    {
        lock (_syncLock) { _spots.Add(spot); }
    }

    public void SetPricingStrategy(IPricingStrategy pricing)
    {
        lock (_syncLock) { _pricing = pricing; }
    }

    public Ticket Park(Vehicle vehicle)
    {
        int freeCount;
        Ticket ticket;

        lock (_syncLock) // Prevents two cars from claiming the same spot concurrently
        {
            var spot = _spots.FirstOrDefault(s => s.IsFree && s.Fits == vehicle.Type)
                       ?? throw new InvalidOperationException($"No free {vehicle.Type} spots available.");

            spot.IsFree = false;
            ticket = new Ticket(Guid.NewGuid(), vehicle, spot, DateTime.UtcNow);
            _activeTickets[ticket.Id] = ticket;
            freeCount = _spots.Count(s => s.IsFree);
        }

        // Invoke observers OUTSIDE the lock to prevent deadlocks
        FreeSpotsChanged?.Invoke(freeCount);
        return ticket;
    }

    public decimal Exit(Guid ticketId)
    {
        int freeCount;
        decimal fee;

        lock (_syncLock)
        {
            if (!_activeTickets.Remove(ticketId, out var ticket))
                throw new KeyNotFoundException("Invalid or already closed ticket.");

            ticket.Spot.IsFree = true;
            fee = _pricing.Calculate(DateTime.UtcNow - ticket.EntryTimeUtc, ticket.Vehicle.Type);
            freeCount = _spots.Count(s => s.IsFree);
        }

        FreeSpotsChanged?.Invoke(freeCount);
        return fee;
    }
}
```

**Interview talking points to highlight:**
* Why `FreeSpotsChanged?.Invoke(...)` is called **outside** the `lock` block (avoids deadlocks if a subscriber takes a lock).
* How injecting a `TimeProvider` (introduced in .NET 8) instead of `DateTime.UtcNow` makes fee calculation 100% deterministic in unit tests.

---

## Scenario Questions (Rapid-Fire)

1. **Multiple payment methods selected at runtime?**
   **Strategy** (`IPaymentStrategy`), resolved via keyed DI (`[FromKeyedServices]`), paired with **Adapter** for third-party gateway SDKs.
2. **Add logging and caching to an existing repository without editing it?**
   **Decorator** (`LoggingRepo` wrapping `CachingRepo` wrapping `SqlRepo`), wired with Scrutor `.Decorate()`.
3. **Notify email, SMS, and push handlers when an order ships?**
   **Observer** (`event` or MediatR `INotification`) inside one process; a **Message Broker** (RabbitMQ / Service Bus) across microservices.
4. **Wrap an ugly legacy SOAP/SDK client behind a clean interface?**
   **Adapter** implementing your own `IShippingClient`.
5. **Order lifecycle with strict allowed/disallowed state transitions?**
   **State** pattern (or the `Stateless` library / MassTransit state machine).
6. **Implement Undo/Redo in an editor or queue background jobs?**
   **Command** pattern with Undo/Redo stacks.
7. **Decorator vs. Proxy vs. Adapter in one sentence each?**
   **Decorator** adds behavior with the *same* interface; **Proxy** controls access with the *same* interface; **Adapter** translates one interface into a *different* interface.
8. **When should you NOT use a design pattern?**
   When the requirement is simple and has only one implementation (YAGNI). Patterns add indirection—introduce them when a second variation appears or testing/maintenance genuinely benefits.

---

## Final Cheat-Sheet: Patterns & SOLID Link

| Pattern | Primary SOLID Principle Served |
| :--- | :--- |
| **Strategy** | OCP, DIP |
| **Factory Method** | OCP, DIP |
| **Decorator** | OCP, SRP |
| **Chain of Responsibility** | OCP, SRP |
| **Observer** | OCP, DIP |
| **Adapter** | DIP, ISP |
| **Facade** | SRP (simplifies complex subsystems) |
| **Command** | SRP, OCP |
| **State** | OCP, SRP |
| **Builder** | SRP (separates construction from representation) |
| **Proxy** | SRP (separates access control from core logic) |
| **Singleton** | *(Often violates DIP if static; prefer DI Singleton lifetime)* |

## If You Only Have 5 Hours Before Your Interview
1. **SOLID** (all five principles + real C# examples)
2. **Strategy**, **Factory**, **Decorator**, **Observer**, **Adapter**, and **State**
3. All **8 Scenario Questions** above