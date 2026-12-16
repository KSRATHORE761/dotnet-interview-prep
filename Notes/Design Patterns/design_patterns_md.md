# Design Patterns (C# / .NET): Interview-Ready Guide

**How each pattern is structured:**

**Interview Definition** → **Remember This (Analogy + One-Line Answer)** → **Diagram in Words** → **Bad Code vs. Good Code** → **Where You've Seen It in .NET** → **When NOT to Use** → **Interview Q&A (Basic to Senior)**.

## Quick-Pick Cheat Table

| If the interviewer asks how to... | Use This Pattern | Category |
| :--- | :--- | :--- |
| Ensure **only one shared instance** exists globally | **Singleton** | Creational |
| **Hide `new` / concrete classes** when creating an object | **Factory Method** | Creational |
| Create **matching families** of related objects | **Abstract Factory** | Creational |
| Build a **complex object step by step** with validation | **Builder** | Creational |
| **Swap algorithms/rules at runtime** without `if/else` | **Strategy** | Behavioral |
| **Notify multiple listeners** when an event happens | **Observer** | Behavioral |
| Turn an action into an object (**Undo/Redo, queue, CQRS**) | **Command** | Behavioral |
| Change object behavior automatically based on **lifecycle state** | **State** | Behavioral |
| Pass a request through handlers that can **process or stop it** | **Chain of Responsibility** | Behavioral |
| **Add behavior** (logging, caching) without changing existing code | **Decorator** | Structural |
| Make **two incompatible interfaces** work together | **Adapter** | Structural |
| Put a **simple interface** in front of a complex subsystem | **Facade** | Structural |
| **Control access** (lazy load, auth check, remote stub) | **Proxy** | Structural |
| Let many components talk through **one central coordinator** instead of to each other | **Mediator** | Behavioral |
| Fix an algorithm's **skeleton** and let subclasses fill in the steps | **Template Method** | Behavioral |
| **Abstract data access** and commit changes as one transaction | **Repository + Unit of Work** | Architectural (PoEAA) |

---

# PART 0: SOLID PRINCIPLES (THE INTERVIEW FOUNDATION)

Design patterns and **SOLID** principles reinforce each other: patterns are proven recipes, SOLID is the yardstick for judging whether a design is healthy. (GoF patterns predate SOLID, so don't say patterns were "invented for" SOLID.)

| Letter | Principle | Interview Definition (Plain English) | C# Example |
| :--- | :--- | :--- | :--- |
| **S** | **Single Responsibility (SRP)** | A class should have **only one reason to change** (one cohesive job). | Don't mix SQL queries, tax rules, and email sending inside `OrderController`. |
| **O** | **Open/Closed (OCP)** | **Open for extension, closed for modification.** Add new features by adding new classes, not editing tested code. | Add a new `IPaymentStrategy` class instead of adding another `else if` to `Checkout`. |
| **L** | **Liskov Substitution (LSP)** | Child classes must be usable anywhere their base class/interface is expected **without breaking behavior**. | Don't inherit `ReadOnlyDocument` from `Document` and throw `NotSupportedException` on `Save()`. |
| **I** | **Interface Segregation (ISP)** | Prefer **small, focused interfaces** over one giant interface so classes aren't forced to implement unused methods. | Split `IWorker` into `IWorkable` and `IEatable` so robots don't have to implement `Eat()`. |
| **D** | **Dependency Inversion (DIP)** | High-level modules should depend on **abstractions (interfaces)**, not concrete classes. | Inject `IEmailSender` into `OrderService` instead of calling `new SmtpEmailSender()`. |

### DIP vs. DI vs. IoC (Classic Follow-Up)

* **DIP** (principle): high-level code depends on abstractions, and low-level details depend on those same abstractions. The *direction* of the dependency is inverted.
* **IoC** (broad idea): something else controls flow or object creation (a framework calls your code; a container builds your objects).
* **DI** (technique): a class receives its dependencies from the outside, usually via the constructor.
* **DI container** (tool): `Microsoft.Extensions.DependencyInjection`, Autofac, etc. automate DI.
* **One-liner:** *DIP is the design rule, IoC is the idea, DI is the technique, the container is the tool.* You can use DI and still violate DIP, for example by injecting concrete classes.

---

# PART A: CREATIONAL PATTERNS (HOW OBJECTS ARE CREATED)

## 1. Singleton

### Interview Definition
**Singleton** is a creational design pattern that restricts a class to **one single instance** in memory and provides a **global access point** to it.

### Remember This
* **Analogy:** A country has only one Prime Minister's office—every department talks to that same office instead of creating a new one for every request.
* **One-line answer:** Singleton guarantees a single shared instance using a `private` constructor and a thread-safe static accessor—though in modern .NET, DI `.AddSingleton<T>()` is preferred.

### Diagram in Words
`Client → AppConfig.Instance → (the single shared object)`. Constructor is `private` so outsiders cannot call `new`.

### Bad Code (Not Thread-Safe)
```csharp
public class AppConfig
{
    private static AppConfig? _instance;
    public static AppConfig Instance => _instance ??= new AppConfig(); // BUG: 2 threads can create 2 instances!
    public AppConfig() { } // BUG: Public constructor lets anyone call new AppConfig()
}
```

### Good Code: 3 Thread-Safe Ways to Write Singleton in C#

#### Way 1: `Lazy<T>` (Best & Recommended in Interviews)
`Lazy<T>` is thread-safe by default (`ExecutionAndPublication` mode) and creates the object only when first accessed.
```csharp
public sealed class AppConfig
{
    private static readonly Lazy<AppConfig> _lazy = new(() => new AppConfig());

    public static AppConfig Instance => _lazy.Value;

    private AppConfig() { } // Blocks external 'new'

    public string Environment { get; } = "Production";
}
```

#### Way 2: Static Field Initializer (Simplest — CLR Guaranteed)
The .NET runtime (CLR) guarantees static field initializers execute once in a thread-safe way before any static member is accessed.
```csharp
public sealed class AppConfig
{
    private static readonly AppConfig _instance = new();

    public static AppConfig Instance => _instance;

    private AppConfig() { }
}
```

#### Way 3: Double-Check Locking (Classic Whiteboard Question)
Often asked to test your understanding of locks and `volatile`.
```csharp
public sealed class AppConfig
{
    private static volatile AppConfig? _instance;
    private static readonly object _lock = new();

    public static AppConfig Instance
    {
        get
        {
            if (_instance is null)                // 1st check: avoids lock overhead once initialized
            {
                lock (_lock)                      // Only one thread enters here
                {
                    if (_instance is null)        // 2nd check: another thread might have created it while waiting
                    {
                        _instance = new AppConfig();
                    }
                }
            }
            return _instance;
        }
    }

    private AppConfig() { }
}
```

### Where You've Seen It in .NET
* DI Container lifetime: `builder.Services.AddSingleton<IAppConfig, AppConfig>()` (the modern replacement for manual Singletons).
* `IMemoryCache` and `ILoggerFactory` are registered as DI singletons. (`Lazy<T>` is a *tool* for building a Singleton, not an example of one.)

### When NOT to Use
* **Unit testing pain:** Static singletons act as hidden global state that cannot be mocked easily (violates DIP).
* **Mutable shared state:** Writing to shared properties across threads requires locks and invites race conditions.
* **Rule of thumb:** Always prefer DI `AddSingleton<T>()` unless you have no DI container.

### Interview Q&A
**Q: How do you make a Singleton thread-safe in C#?**

A: Use `Lazy<T>`, a `static readonly` field initializer, or double-check locking with `lock` and `volatile`.

**Q: Can you write a Singleton without `sealed`? Why do people add `sealed`?**

A: Yes, a `private` constructor already stops any external class from inheriting it. However, a **nested class** declared *inside* the Singleton can still access its `private` constructor and subclass it. Adding `sealed` closes that loophole completely.

**Q: Why is `volatile` required in double-check locking?**

A: Without `volatile`, CPU or compiler instruction reordering could assign a non-null memory reference to `_instance` *before* the constructor finishes setting fields, causing a second thread to read a half-constructed object.

**Q: Singleton vs. Static Class?**

A: A static class cannot implement interfaces, inherit, or be passed as a parameter/mocked. A Singleton is a real object instance, so it can implement interfaces and be disposed or swapped.

---

## 2. Factory Method (+ Abstract Factory)

### Interview Definition
* **Factory Method (GoF):** A creational pattern that defines a method for creating an object but lets **subclasses** decide which concrete class to instantiate, so callers never use `new` on a concrete type. (A static `switch`-based helper is the **Simple Factory** idiom: very common, but not the GoF pattern. Interviewers do probe this difference.)
* **Abstract Factory:** Creates **families of related or dependent objects** without specifying their concrete classes.

### Remember This
* **Analogy:** At a restaurant, you don't walk into the kitchen to assemble your burger—you tell the counter what you want, and the kitchen (the factory) hands you the finished meal behind a standard menu item.
* **One-line answer:** Factory decouples object creation from object usage so adding new concrete types doesn't force edits across your business logic. Caveat: a Simple Factory still has a `switch` you must edit, so it centralizes the change (SRP) rather than removing it. True OCP comes from Factory Method subclasses or DI registration (keyed services).

### Diagram in Words
`Client → NotificationFactory.Create("email") → returns INotifier (EmailNotifier or SmsNotifier)`. Client calls `notifier.Send(msg)` without knowing the concrete type.

### Bad Code
```csharp
public class AlertService
{
    public void Alert(string channel, string msg)
    {
        INotifier notifier;
        if (channel == "email") notifier = new EmailNotifier();
        else if (channel == "sms") notifier = new SmsNotifier();
        else throw new ArgumentException("Unknown channel");

        notifier.Send(msg); // Every new channel forces editing this class!
    }
}
```

### Good Code

#### A. Classic GoF Factory Method (Subclasses decide)
```csharp
public interface INotifier { void Send(string message); }
public class EmailNotifier : INotifier { public void Send(string m) => Console.WriteLine($"Email: {m}"); }
public class SmsNotifier   : INotifier { public void Send(string m) => Console.WriteLine($"SMS: {m}"); }

public abstract class NotificationCreator
{
    protected abstract INotifier CreateNotifier(); // Factory Method

    public void Notify(string message)
    {
        var notifier = CreateNotifier();
        notifier.Send(message);
    }
}

public class EmailNotificationCreator : NotificationCreator
{
    protected override INotifier CreateNotifier() => new EmailNotifier();
}
```

#### B. Simple Factory (Most common day-to-day C# style)
```csharp
public static class NotifierFactory
{
    public static INotifier Create(string channel) => channel.ToLowerInvariant() switch
    {
        "email" => new EmailNotifier(),
        "sms"   => new SmsNotifier(),
        _ => throw new ArgumentException($"Unknown channel: {channel}")
    };
}
```

> **Note:** the Simple Factory above puts the `switch` in one place instead of many, but it does not remove it, so adding a channel still means editing the factory.

#### C. Modern .NET 8+ Keyed DI (Replaces manual factories in ASP.NET Core)
```csharp
builder.Services.AddKeyedTransient<INotifier, EmailNotifier>("email");
builder.Services.AddKeyedTransient<INotifier, SmsNotifier>("sms");

public class AlertService([FromKeyedServices("email")] INotifier notifier)
{
    public void Alert(string msg) => notifier.Send(msg);
}
```

### Short Note: Abstract Factory
Use when you must create a **consistent family** of objects that belong together (e.g., SQL Server vs. PostgreSQL connection + command):
```csharp
public interface IDbFactory
{
    IDbConnection CreateConnection();
    IDbCommand CreateCommand();
}
```

### Where You've Seen It in .NET
`IHttpClientFactory`, `ILoggerFactory.CreateLogger()`, `IDbContextFactory<T>`, and `DbProviderFactory` (Abstract Factory). (`Func<T>` auto-factories come from containers like Autofac; the built-in MS.DI needs you to register them yourself.)

### When NOT to Use
Only one concrete implementation exists and no variation is expected—just use `new` or standard constructor DI.

### Interview Q&A
**Q: Factory Method vs. Abstract Factory?**

A: **Factory Method** creates *one* product (typically via inheritance/override). **Abstract Factory** creates a *family* of related products (via composition) so they match each other.

**Q: Factory vs. Dependency Injection?**

A: DI wires known dependencies at startup/request scope. Factories create objects **on demand at runtime**, usually based on runtime values (like user input or message type).

**Q: Simple Factory vs. Factory Method?**

A: A **Simple Factory** is one class (often static) with a `switch` that returns the right type. It is not a GoF pattern. **Factory Method** defines a creation method in a base class and lets **subclasses** override it to pick the concrete type. Simple Factory centralizes the `switch`; Factory Method removes it through inheritance, so adding a type means adding a subclass instead of editing existing code.

---

## 3. Builder

### Interview Definition
**Builder** is a creational pattern that constructs a **complex object step by step**, separating construction logic from the final representation and allowing validation before the object is created.

### Remember This
* **Analogy:** Ordering a custom Subway sandwich—you pick the bread, cheese, veggies, and sauce step by step, and only at the end does the staff wrap it up into a finished sandwich (`Build()`).
* **One-line answer:** Builder eliminates unreadable "telescoping constructors" and ensures an immutable, validated object is produced at `Build()`.

### Diagram in Words
`Client → builder.SetSize("large").AddTopping("Olives").Build() → Valid Pizza object`.

### Bad Code
```csharp
// Telescoping constructor: what do true, false, null, true even mean?!
var pizza = new Pizza("large", true, false, true, false, null, "thin", true);
```

### Good Code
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
            throw new InvalidOperationException("Add at least one topping.");

        return new Pizza
        {
            Size = _size,
            Crust = _crust,
            Toppings = [.. _toppings], // Snapshot copy: reusing the builder can't mutate a Pizza already built
            ExtraCheese = _extraCheese
        };
    }
}

// Usage
var pizza = new PizzaBuilder()
    .Size("large")
    .Crust("thin")
    .AddTopping("Olives")
    .ExtraCheese()
    .Build();
```

### Where You've Seen It in .NET
`WebApplication.CreateBuilder()`, `StringBuilder`, `UriBuilder`, `ConfigurationBuilder`, `SqlConnectionStringBuilder`, `DbContextOptionsBuilder`.

### When NOT to Use
Simple DTOs/entities with 2–4 properties: C# **object initializers**, `required` properties, named arguments, or `record` types with `with` expressions are much simpler.

### Interview Q&A
**Q: Builder vs. Factory?**

A: Factory returns a complete object in **one call**. Builder constructs a complex object **across multiple steps** and runs final validation inside `Build()`.

**Q: Why do Builder methods return `this`?**

A: To support a **fluent interface** (method chaining).

**Q: Why does `Build()` copy the toppings list instead of wrapping it?**

A: A read-only wrapper is only a *view* over the builder's mutable list. If the builder is reused, the already-built object would change. Copying in `Build()` guarantees the product is truly immutable.

---

# PART B: BEHAVIORAL PATTERNS (HOW OBJECTS COMMUNICATE & ACT)

## 4. Strategy

### Interview Definition
**Strategy** is a behavioral pattern that defines a **family of interchangeable algorithms**, encapsulates each one in its own class, and lets the client swap them at runtime without changing the context class.

### Remember This
* **Analogy:** Google Maps navigation—your destination stays the same, but you can switch the routing strategy between *Fastest*, *Avoid Tolls*, or *Walking* at runtime.
* **One-line answer:** Strategy replaces growing `if/else` or `switch` blocks with clean polymorphism so new rules can be added without modifying existing code (OCP).

### Diagram in Words
`Checkout (Context) holds IPaymentStrategy → delegates Pay() to CardPayment, PaypalPayment, or UpiPayment`.

### Bad Code
```csharp
public class Checkout
{
    public void Pay(string method, decimal amount)
    {
        if (method == "card")        { /* card logic */ }
        else if (method == "paypal") { /* paypal logic */ }
        else if (method == "upi")    { /* upi logic */ }
        // Violates Open/Closed Principle every time a payment method is added!
    }
}
```

### Good Code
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

> **Note:** here `Checkout` *selects* a strategy by key from the injected set, a common DI-friendly variant. In the textbook version the context holds a single strategy chosen by the caller (`new Checkout(new CardPayment())`).

### Where You've Seen It in .NET
`IComparer<T>` / `Comparison<T>` passed to `List<T>.Sort()`, `IEqualityComparer<T>` in `Dictionary<TKey, TValue>`, `IAuthenticationHandler`, `IPasswordHasher<TUser>`, or passing a `Func<T, TResult>` delegate.

### When NOT to Use
Only 2 simple cases that never change—a clean C# `switch` expression is easier to read.

### Interview Q&A
**Q: Strategy vs. State (they have the exact same UML diagram)?**

A: In **Strategy**, the *caller/client* chooses which algorithm to pass in, and strategies don't know about each other. In **State**, the *object itself* transitions automatically from one state to another as lifecycle events occur.

**Q: Which SOLID principles does Strategy follow?**

A: **Open/Closed Principle** (add new strategy classes without editing `Checkout`) and **Dependency Inversion** (`Checkout` depends on `IPaymentStrategy`).

---

## 5. Observer

### Interview Definition
**Observer** is a behavioral pattern that defines a **one-to-many dependency** between objects so that when one object (the Subject/Publisher) changes state, all registered dependents (Observers/Subscribers) are notified automatically.

### Remember This
* **Analogy:** Subscribing to a YouTube channel—when the creator uploads a video, YouTube notifies all subscribers automatically; subscribers can join or leave anytime without changing the creator's code.
* **One-line answer:** Observer decouples an event publisher from its listeners using C# `event`s or observer interfaces—just remember to unsubscribe (`-=`) to avoid memory leaks.

### Diagram in Words
`StockTicker (Subject) holds Subscribers → SetPrice() fires PriceChanged → EmailAlert and Dashboard react independently`.

### Bad Code
```csharp
public class StockTicker
{
    private readonly EmailAlert _email = new();
    private readonly Dashboard _dash = new();

    public void SetPrice(decimal price)
    {
        _email.Send(price);   // Publisher knows every concrete listener!
        _dash.Refresh(price);
    }
}
```

### Good Code (Idiomatic C# `event` + Thread-Safe Invocation)
```csharp
public class StockTicker
{
    public event EventHandler<decimal>? PriceChanged;

    public void SetPrice(decimal newPrice)
    {
        // '?.Invoke' is already thread-safe: the compiler reads the delegate once into a temp,
        // so a concurrent unsubscribe can't cause a NullReferenceException.
        // (The old 'var handler = PriceChanged;' local copy is no longer needed.)
        PriceChanged?.Invoke(this, newPrice);
    }
}

// Usage
var ticker = new StockTicker();
EventHandler<decimal> emailListener = (_, price) => Console.WriteLine($"Email alert: {price}");

ticker.PriceChanged += emailListener;
ticker.PriceChanged += (_, price) => Console.WriteLine($"Dashboard updated: {price}");

ticker.SetPrice(101.5m);

// Unsubscribe when done so GC can collect the listener!
ticker.PriceChanged -= emailListener;
```

### Where You've Seen It in .NET
C# `event` / `delegate`, `INotifyPropertyChanged` (WPF/MAUI), `IObservable<T>` / `IObserver<T>` (Rx.NET), `CancellationToken.Register()`, `IChangeToken` (configuration reload), SignalR.

### When NOT to Use
* **Across microservices:** Observer is strictly **in-memory** (single process). Across microservices, use a **message broker** (RabbitMQ / Kafka / Azure Service Bus).
* **Long-lived publishers with short-lived subscribers:** Forgetting `-=` keeps the subscriber alive in memory (classic .NET memory leak).

### Interview Q&A
**Q: How can C# events cause memory leaks, and how do you prevent them?**

A: The publisher holds a strong reference to every subscriber's delegate. If a long-lived Singleton raises events and short-lived objects subscribe without unsubscribing (`-=`), the Garbage Collector cannot reclaim them. Fix by unsubscribing in `Dispose()` or using weak event patterns.

**Q: Observer vs. Pub/Sub?**

A: **Observer** is synchronous and in-process (subject directly calls observers). **Pub/Sub** decouples publisher and subscriber completely via an intermediary message broker or event bus.

**Q: What happens if one event handler throws?**

A: With a plain multicast delegate, the exception propagates to the publisher and the remaining handlers **never run**. If handlers must be isolated, loop over `GetInvocationList()` and wrap each call in its own `try/catch`.

---

## 6. Command

### Interview Definition
**Command** is a behavioral pattern that encapsulates a **request or action as a standalone object**, allowing you to parameterize, queue, log, audit, or **undo/redo** operations.

### Remember This
* **Analogy:** A waiter's order slip at a restaurant—the waiter writes your order on a slip (Command) and clips it to the kitchen rail so cooks can queue, execute, or void it later.
* **One-line answer:** Command turns method calls into first-class objects, enabling Undo/Redo stacks, background job queues, and CQRS/MediatR handlers.

### Diagram in Words
`Client creates AppendCommand(editor, "Hello") → CommandHistory.Run(cmd) executes & pushes to the Undo stack → Undo() pops, reverses it, and pushes it to the Redo stack → Redo() re-executes it`.

### Bad Code
```csharp
editor.Text += "Hello"; // Direct mutation: no history, no queue, no Undo!
```

### Good Code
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
    private readonly Stack<ICommand> _redoStack = new();

    public void Run(ICommand command)
    {
        command.Execute();
        _undoStack.Push(command);
        _redoStack.Clear(); // A brand-new action invalidates the redo history
    }

    public void Undo()
    {
        if (_undoStack.TryPop(out var command))
        {
            command.Undo();
            _redoStack.Push(command);
        }
    }

    public void Redo()
    {
        if (_redoStack.TryPop(out var command))
        {
            command.Execute();
            _undoStack.Push(command);
        }
    }
}

// Usage
var editor = new TextEditor();
var history = new CommandHistory();
history.Run(new AppendCommand(editor, "Hello "));
history.Run(new AppendCommand(editor, "World"));
history.Undo(); // editor.Text == "Hello "
history.Redo(); // editor.Text == "Hello World"
```

> **Name clash:** this `ICommand` is a custom interface. In WPF/MAUI, `System.Windows.Input.ICommand` is a different (UI-binding) interface. Rename yours (e.g. `IUndoableCommand`) if both are in scope.

### Where You've Seen It in .NET
**MediatR** (`IRequest<T>` + `IRequestHandler<TRequest, TResponse>`), CQRS commands, `System.Windows.Input.ICommand` (MVVM), Hangfire background jobs, `Channel<T>` work items.

> **Heads-up:** recent MediatR versions moved to a commercial license. Verify the current terms before recommending it in an answer, and know the alternatives (hand-rolled handlers, Wolverine, source-generated mediators).

### When NOT to Use
Simple direct method calls where you don't need undo, queuing, auditing, or middleware pipelines.

### Interview Q&A
**Q: Where is the Command pattern used in modern ASP.NET Core backends?**

A: In **CQRS** architectures (often with **MediatR**), where each write operation (`PlaceOrderCommand`) is modeled as an immutable record passed through logging/validation/transaction pipeline behaviors to a single handler.

**Q: Command vs. Strategy?**

A: **Command** encapsulates *what action to execute* (often queued or undone). **Strategy** encapsulates *how an algorithm works* (interchangeable ways to compute something).

---

## 7. State

### Interview Definition
**State** is a behavioral pattern that lets an object **alter its behavior when its internal state changes**, appearing as if the object changed its class—eliminating large state-machine `if/else` blocks.

### Remember This
* **Analogy:** Your phone's power button—when *Locked*, pressing it wakes the lock screen; when *Unlocked*, pressing it sleeps the screen; when *Powered Off*, holding it boots the OS.
* **One-line answer:** State moves state-specific rules and valid transitions into dedicated state classes instead of scattering `switch(status)` checks everywhere.

### Diagram in Words
`Order (Context) holds current IOrderState → delegates Advance() / Cancel() to _state → ConcreteState runs rules and transitions Order to next state`.

### Bad Code
```csharp
public class Order
{
    public string Status { get; private set; } = "New";

    public void Advance()
    {
        if (Status == "New") Status = "Paid";
        else if (Status == "Paid") Status = "Shipped";
        else if (Status == "Shipped") Status = "Delivered";
        else throw new InvalidOperationException();
    }

    public void Cancel()
    {
        if (Status is "Shipped" or "Delivered") throw new InvalidOperationException("Too late!");
        Status = "Cancelled";
    }
}
```

### Good Code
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
    public void Cancel(Order o)  => o.SetState(new CancelledState()); // Trigger refund here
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
    public void Advance(Order o) => throw new InvalidOperationException("Cancelled order.");
    public void Cancel(Order o)  { /* Idempotent no-op */ }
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

> **Senior tip:** concrete states hold no data, so they can be cached as static singletons instead of `new`-ing one on every transition.

### Where You've Seen It in .NET
**Stateless** library and **MassTransit Saga State Machines** (`MassTransitStateMachine<T>`). Related, but *state machines* rather than the GoF class-per-state pattern: Polly `CircuitBreaker` (`Closed → Open → HalfOpen`) and the compiler-generated `async/await` state machine.

### When NOT to Use
Only 2–3 states with trivial transitions—an `enum` + `switch` expression is cleaner and avoids creating 5 classes.

### Interview Q&A
**Q: State vs. Strategy?**

A: Both use composition and polymorphism. In **Strategy**, the client injects an algorithm and it stays fixed. In **State**, the object transitions *itself* across valid states over its lifecycle.

---

## 8. Chain of Responsibility

### Interview Definition
**Chain of Responsibility** is a behavioral pattern that passes a request along a **chain of handlers**, where each handler decides either to process/enrich the request and pass it to the next handler, or **stop it early (short-circuit)**.

### Remember This
* **Analogy:** Customer support escalation—Tier 1 tries to solve your ticket; if it's too complex, they escalate to Tier 2, who either resolves it or passes it to Engineering.
* **One-line answer:** Chain of Responsibility decouples request senders from a sequence of processing steps and allows any step to short-circuit cleanly.

### Diagram in Words
`Request → AuthHandler → RateLimitHandler → ValidationHandler → Controller (any handler can stop early)`.

### Bad Code
```csharp
public void Handle(HttpRequestContext ctx)
{
    if (!ctx.IsAuthenticated) { ctx.StatusCode = 401; return; }
    if (ctx.IsRateLimited)    { ctx.StatusCode = 429; return; }
    if (!ctx.IsValid)         { ctx.StatusCode = 400; return; }
    Execute(ctx); // Adding/reordering steps requires editing this method every time
}
```

### Good Code
```csharp
// Minimal request model so the example is self-contained
public class HttpRequestContext
{
    public bool IsAuthenticated { get; init; }
    public bool IsRateLimited   { get; init; }
    public bool IsValid         { get; init; }
    public int  StatusCode      { get; set; } = 200;
}

public abstract class RequestHandler
{
    private RequestHandler? _next;

    // Returns 'next' so links can be chained fluently: a.SetNext(b).SetNext(c)
    public RequestHandler SetNext(RequestHandler next) { _next = next; return next; }

    // Default behavior: pass the request along the chain
    public virtual void Handle(HttpRequestContext ctx) => _next?.Handle(ctx);
}

public class AuthHandler : RequestHandler
{
    public override void Handle(HttpRequestContext ctx)
    {
        if (!ctx.IsAuthenticated) { ctx.StatusCode = 401; return; } // Short-circuit
        base.Handle(ctx);                                           // Pass along
    }
}

public class RateLimitHandler : RequestHandler
{
    public override void Handle(HttpRequestContext ctx)
    {
        if (ctx.IsRateLimited) { ctx.StatusCode = 429; return; }
        base.Handle(ctx);
    }
}

public class ValidationHandler : RequestHandler
{
    public override void Handle(HttpRequestContext ctx)
    {
        if (!ctx.IsValid) { ctx.StatusCode = 400; return; }
        base.Handle(ctx);
    }
}

// Wiring the chain
var auth = new AuthHandler();
auth.SetNext(new RateLimitHandler()).SetNext(new ValidationHandler());

var ctx = new HttpRequestContext { IsAuthenticated = true, IsRateLimited = false, IsValid = true };
auth.Handle(ctx); // 401 / 429 / 400 stop the chain early; otherwise StatusCode stays 200
```

### Where You've Seen It in .NET
* **ASP.NET Core Middleware Pipeline** (`app.Use(...)` calling `await next()` or short-circuiting with `401`/`429`).
* **`HttpClient` `DelegatingHandler` chain** (Auth handler → Retry handler → Logging handler).
* **MediatR `IPipelineBehavior<TRequest, TResponse>`**.

### When NOT to Use
Every request must unconditionally execute all steps in a fixed order without short-circuiting.

### Interview Q&A
**Q: How does ASP.NET Core Middleware relate to Chain of Responsibility and Decorator?**

A: It is primarily **Chain of Responsibility**: each middleware can handle the request, pass it on via `next()`, or **short-circuit** by returning early. Because each middleware also wraps `next` and can run code *before and after* `await next()` (the "onion" model), it resembles **Decorator**. Calling it a pure Decorator is debatable, so say "Chain of Responsibility with decorator-like wrapping" and be ready to explain why.

---

# PART C: STRUCTURAL PATTERNS (HOW OBJECTS ARE COMPOSED)

## 9. Decorator

### Interview Definition
**Decorator** is a structural pattern that **dynamically attaches new behaviors** (such as logging, caching, or retries) to an object by wrapping it inside another object that implements the **same interface**.

### Remember This
* **Analogy:** Wearing winter layers—you wear a thermal shirt, then a sweater, then a waterproof jacket. You are still the same person underneath, and each layer adds warmth or rain protection without changing your body.
* **One-line answer:** Decorator adds cross-cutting features around a service at runtime without modifying its source code (OCP/SRP) or creating subclass explosions.

### Diagram in Words
`Client → LoggingDecorator → CachingDecorator → SqlOrderRepository` (all implement `IOrderRepository`).

### Bad Code
```csharp
public class OrderRepository
{
    public Order? Get(int id)
    {
        _logger.LogInformation("Getting order...");      // Logging mixed with SQL
        if (_cache.TryGetValue(id, out var o)) return o; // Caching mixed with SQL
        return _db.Orders.Find(id);
    }
}
```

### Good Code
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

// Clean DI registration using Scrutor NuGet package:
// builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
// builder.Services.Decorate<IOrderRepository, CachingOrderRepository>();
// builder.Services.Decorate<IOrderRepository, LoggingOrderRepository>();
```

### Where You've Seen It in .NET
ASP.NET Core Middleware (decorator-*like* wrapping, though primarily Chain of Responsibility), `DelegatingHandler`, `Stream` wrappers (`new GZipStream(new BufferedStream(fileStream), ...)`), MediatR `IPipelineBehavior`, **Scrutor** `.Decorate()`.

### When NOT to Use
Only one implementation exists and you don't need to toggle or combine cross-cutting concerns. (Also watch wrapping order: `Logging(Caching(Repo))` logs cache hits; `Caching(Logging(Repo))` logs only DB hits.)

### Interview Q&A
**Q: Decorator vs. Inheritance?**

A: Inheritance is static (fixed at compile time) and causes class explosion (`CachedLoggedRetryRepo`). Decorator composes behaviors dynamically at runtime using interfaces.

**Q: Decorator vs. Proxy?**

A: Both wrap the same interface, so their code looks similar. **Decorator** *adds new responsibilities* (logging, caching), whereas **Proxy** *controls access or lifecycle* of the underlying object (lazy loading, permission check, remote call).

---

## 10. Adapter

### Interview Definition
**Adapter** is a structural pattern that acts as a **translator between two incompatible interfaces**, allowing a legacy or third-party class to work with your application's expected interface without modifying either side.

### Remember This
* **Analogy:** A travel power plug adapter—your UK/Indian laptop charger won't fit a European wall outlet, so you put an adapter in between that translates the pins without modifying your laptop or the wall socket.
* **One-line answer:** Adapter wraps a third-party/legacy SDK behind an interface owned by your domain so vendor lock-in stays isolated to one class.

### Diagram in Words
`YourApp → IPaymentProcessor ← LegacyBankAdapter (wraps LegacyBankSdk) → LegacyBankSdk`.

### Bad Code
```csharp
// Domain code directly coupled to an awkward third-party SDK signature
var sdk = new LegacyBankSdk();
int status = sdk.ExecuteTxn(amount.ToString("F2"), "INR", cardNumber);
```

### Good Code
```csharp
// 1. Clean interface owned by YOUR domain
public interface IPaymentProcessor
{
    bool Charge(decimal amount, string cardNumber);
}

// 2. Third-party / legacy class you cannot edit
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

### Where You've Seen It in .NET
`StreamReader` / `StreamWriter` (adapting a byte `Stream` to text), `TaskCompletionSource` (wrapping callback/event APIs as `Task`), and wrappers around third-party SDKs hidden behind your own interface. (Names like `DbDataAdapter` match by name only; don't cite them as GoF Adapters.)

### When NOT to Use
You own both classes—just change the interface directly instead of adding an adapter layer.

### Interview Q&A
**Q: Adapter vs. Facade?**

A: **Adapter** converts *one existing interface* into *another interface* so two incompatible components can work together. **Facade** creates a *brand-new, simplified interface* over a whole complex subsystem.

---

## 11. Facade

### Interview Definition
**Facade** is a structural pattern that provides a **single, simplified high-level interface** to a complex subsystem of multiple classes, reducing coupling for callers.

### Remember This
* **Analogy:** Pressing one "Movie Night" button on a universal remote—behind the scenes it turns on the TV, switches to HDMI 2, powers on the soundbar, and dims the lights.
* **One-line answer:** Facade hides multi-step subsystem coordination behind one clean method while still leaving lower-level classes accessible if needed.

### Diagram in Words
`Controller → OrderFacade.PlaceOrder() → (InventoryService, PaymentService, ShippingService, EmailSender)`.

### Bad Code
```csharp
// Controller knows every subsystem step and exact order
inventory.Reserve(order);
payment.Charge(order);
shipping.CreateLabel(order);
email.Send(order.CustomerEmail, "Confirmed", "Your order is on its way!");
```

### Good Code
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

// Controller stays thin:
// _orderFacade.PlaceOrder(order);
```

> **Senior caveat:** this facade has no failure handling. If `Charge` throws after `Reserve`, stock stays reserved. In real code, add compensation (release the reservation, refund) or, when the steps cross services, a saga/outbox. Expect this follow-up.

### Where You've Seen It in .NET
Application Service layer classes, `File.ReadAllText()` (hides `FileStream` + `StreamReader` + `Encoding`), and `HttpClient.GetStringAsync()`. (EF Core `DbContext` is better described as Unit of Work/Repository than as a Facade.)

### When NOT to Use
**God-class trap:** Don't turn a Facade into a 2,000-line class packed with business rules. Keep it strictly focused on coordinating calls.

### Interview Q&A
**Q: Does a Facade block callers from using the underlying subsystem classes directly?**

A: No—advanced callers can still talk to the subsystem classes directly; the Facade just provides a convenient default entry point.

---

## 12. Proxy

### Interview Definition
**Proxy** is a structural pattern that provides a **surrogate or placeholder object** with the **same interface** to control access to the real object (for lazy initialization, authorization, caching, or remote communication).

### Remember This
* **Analogy:** A CEO's executive assistant—you send meeting requests through the assistant using the same calendar interface, and the assistant checks your clearance, filters spam, and only disturbs the CEO when necessary.
* **One-line answer:** Proxy stands in front of a real object with the exact same interface to control *when* or *whether* the real object is created or called.

### Diagram in Words
`Client → IReport ← Proxy (Lazy / Auth check) → RealHeavyReport`.

### Bad Code
```csharp
var report = new HeavyReport(filePath); // Loads 500 MB into RAM immediately, even if user never reads it!
```

### Good Code (Virtual/Lazy Proxy + Protection Proxy)
```csharp
public interface IReport { string Read(); }

public class HeavyReport(string path) : IReport
{
    private readonly string _content = File.ReadAllText(path); // Expensive operation
    public string Read() => _content;
}

// 1. Virtual (Lazy) Proxy: delays creation until Read() is actually called
public class LazyReportProxy(string path) : IReport
{
    // Lazy<T> is thread-safe by default; a plain '??=' would race if two threads call Read() at once
    private readonly Lazy<HeavyReport> _realReport = new(() => new HeavyReport(path));
    public string Read() => _realReport.Value.Read();
}

// 2. Protection Proxy: enforces role check before delegating
public class SecureReportProxy(IReport inner, IUserContext user) : IReport
{
    public string Read() => user.IsInRole("Admin")
        ? inner.Read()
        : throw new UnauthorizedAccessException("Admin role required.");
}
```

### Where You've Seen It in .NET
EF Core **lazy-loading proxies** (`UseLazyLoadingProxies()`), **gRPC / WCF client stubs** (Remote Proxy), and `DispatchProxy` / Castle DynamicProxy. (`Lazy<T>` is the tool you would use *inside* a virtual proxy, but it is not a proxy itself: it doesn't share the target's interface.)

### When NOT to Use
* Adds indirection with no lazy-loading, security, caching, or remote-access requirement.
* In EF Core, lazy-loading proxies frequently cause accidental **N+1 database query** performance bugs.

### Interview Q&A
**Q: What are the main types of Proxy?**

A: **Virtual Proxy** (lazy initialization), **Protection Proxy** (authorization/access control), **Remote Proxy** (local stub representing a remote service like gRPC), and **Caching/Smart Proxy**.

**Q: Decorator vs. Proxy vs. Adapter in one sentence each?**

A: **Decorator** adds behavior with the *same* interface; **Proxy** controls access with the *same* interface; **Adapter** translates one interface into a *different* interface.

---

# PART D: MORE PATTERNS .NET INTERVIEWERS ASK ABOUT

## 13. Mediator

### Interview Definition
**Mediator** is a behavioral pattern that centralizes how a group of objects communicate. Components talk to the mediator instead of to each other, so they stay decoupled and the interaction rules live in one place.

### Remember This
* **Analogy:** An air-traffic control tower. Pilots never radio each other directly; every message goes through the tower, which sees the whole picture.
* **One-line answer:** Mediator replaces a tangled many-to-many web of references with a hub-and-spoke design where each component knows only the mediator.

### Diagram in Words
`Alice → ChatRoom (Mediator) → Bob, Carol`. Alice never holds a reference to Bob or Carol.

### Bad Code
```csharp
// Every participant knows every other participant: N objects need N*(N-1) references
alice.Friends.AddRange([bob, carol]);
bob.Friends.AddRange([alice, carol]);
carol.Friends.AddRange([alice, bob]);
```

### Good Code
```csharp
public interface IChatMediator
{
    void Join(Participant participant);
    void Broadcast(string message, Participant sender);
}

public class ChatRoom : IChatMediator
{
    private readonly List<Participant> _members = [];

    public void Join(Participant participant) => _members.Add(participant);

    public void Broadcast(string message, Participant sender)
    {
        foreach (var member in _members.Where(m => m != sender))
            member.Receive(sender.Name, message);
    }
}

public class Participant(string name, IChatMediator room)
{
    public string Name { get; } = name;
    public void Say(string message) => room.Broadcast(message, this);
    public void Receive(string from, string message) =>
        Console.WriteLine($"{Name} received '{message}' from {from}");
}

// Usage
var room = new ChatRoom();
var alice = new Participant("Alice", room);
var bob   = new Participant("Bob", room);
room.Join(alice);
room.Join(bob);
alice.Say("Hi!"); // Bob receives it; Alice never references Bob
```

### Where You've Seen It in .NET
**MediatR**-style in-process mediators (one request goes to one handler, a notification goes to many), and `WeakReferenceMessenger` in CommunityToolkit.Mvvm for decoupled ViewModel communication.

### When NOT to Use
* When only two components interact (a direct call is simpler).
* When the mediator starts accumulating all the business logic and becomes a God class.

### Interview Q&A
**Q: Mediator vs. Observer?**

A: **Observer** is one-to-many broadcast: the subject doesn't know or care who listens. **Mediator** coordinates many-to-many interactions and holds the *rules* about who talks to whom. Colleagues know the mediator, and the mediator knows its colleagues.

**Q: Mediator vs. Facade?**

A: A **Facade** simplifies access to a subsystem one way; the subsystem doesn't know the facade exists. A **Mediator** is two-way: the colleagues actively communicate *through* it.

---

## 14. Template Method

### Interview Definition
**Template Method** is a behavioral pattern that defines the skeleton of an algorithm in a base class and lets subclasses override specific steps without changing the overall order.

### Remember This
* **Analogy:** A recipe card. The steps and order are fixed (prep, cook, plate); only the ingredients and some details change per dish.
* **One-line answer:** The base class controls the algorithm's flow, and subclasses plug in the varying steps (the "Hollywood Principle": don't call us, we'll call you).

### Diagram in Words
`DataImporter.Import() → Read() → Parse() → Validate() → Save()`, where `Read`, `Parse`, and `Save` are overridden by `CsvImporter` / `JsonImporter`.

### Bad Code
```csharp
// CsvImporter and JsonImporter both repeat: read file → parse → validate → save.
// Fixing a bug in the flow means editing both, and the order can drift apart.
```

### Good Code
```csharp
public abstract class DataImporter
{
    // The template method: fixed order, intentionally NOT virtual so subclasses can't reorder it
    public void Import(string path)
    {
        var raw  = Read(path);
        var rows = Parse(raw);
        Validate(rows);
        Save(rows);
    }

    protected abstract string Read(string path);
    protected abstract List<string[]> Parse(string raw);
    protected abstract void Save(List<string[]> rows);

    // Hook: optional step with a sensible default
    protected virtual void Validate(List<string[]> rows)
    {
        if (rows.Count == 0) throw new InvalidOperationException("File contains no rows.");
    }
}

public sealed class CsvImporter : DataImporter
{
    protected override string Read(string path) => File.ReadAllText(path);

    protected override List<string[]> Parse(string raw) =>
        raw.Split('\n', StringSplitOptions.RemoveEmptyEntries)
           .Select(line => line.Split(','))
           .ToList();

    protected override void Save(List<string[]> rows) =>
        Console.WriteLine($"Saved {rows.Count} rows");
}
```

### Where You've Seen It in .NET
`BackgroundService` (`StartAsync` drives the lifecycle and you override `ExecuteAsync`), `DbContext.OnModelCreating` / `OnConfiguring` hooks, and abstract `Stream` (you override `Read` / `Write` while the base class builds the rest on top).

### When NOT to Use
* When you need to swap the whole algorithm at runtime (use Strategy).
* When the inheritance hierarchy grows deep or fragile; prefer composition.

### Interview Q&A
**Q: Template Method vs. Strategy?**

A: Template Method uses **inheritance** (the variation is fixed at compile time and only some steps change). Strategy uses **composition** (the whole algorithm can be swapped at runtime). Prefer Strategy when in doubt, since inheritance couples you tightly to the base class.

---

## 15. Repository + Unit of Work

> These two come from Martin Fowler's *Patterns of Enterprise Application Architecture*, not the GoF book, but they are asked about constantly in .NET interviews.

### Interview Definition
A **Repository** is a collection-like abstraction over data access, so business code asks for objects without knowing about SQL or the database. A **Unit of Work** tracks the changes made during a business operation and commits them together as one transaction.

### Remember This
* **Analogy:** A library desk (Repository: you ask for a book, not for the shelf location) and a checkout slip (Unit of Work: all your borrowed books are recorded in one transaction).
* **One-line answer:** Repository hides *how* data is fetched; Unit of Work decides *when* and *together with what* it is saved.

### Diagram in Words
`OrderService → IOrderRepository (queries/adds) + IUnitOfWork.SaveChangesAsync() (one commit)`

### Bad Code
```csharp
public class OrderService
{
    public void Place(Order order)
    {
        using var conn = new SqlConnection("...");        // Connection + SQL inside business logic
        conn.Execute("INSERT INTO Orders ...", order);    // Hard to unit test, tied to one database
    }
}
```

### Good Code
```csharp
public interface IOrderRepository
{
    Task<Order?> GetAsync(int id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public class OrderService(IOrderRepository orders, IUnitOfWork uow)
{
    public async Task PlaceAsync(Order order, CancellationToken ct)
    {
        await orders.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct); // One commit for everything changed in this operation
    }
}
```

### Where You've Seen It in .NET
EF Core: `DbSet<T>` behaves like a Repository, and `DbContext.SaveChangesAsync()` behaves like a Unit of Work (it tracks changes and commits them in a single transaction).

### When NOT to Use
* As a thin, generic pass-through (`IRepository<T>` with `GetAll`, `Add`, `Delete`) over EF Core. It adds indirection without adding value and often leaks `IQueryable` anyway.

### Interview Q&A
**Q: Do you need a Repository on top of EF Core?**

A: It is a debated topic, so give a balanced answer. EF Core already implements both patterns. A custom repository is justified when you want domain-focused query methods, a swappable persistence layer, or tests that avoid EF. Otherwise it is extra code. Many teams test against a real database (for example with Testcontainers) instead of mocking repositories.

---

# PART E: PUTTING IT TOGETHER (LLD & INTERVIEW SCENARIOS)

## Mini LLD Practice: Thread-Safe Parking Lot (Applying 5 Patterns)

**Requirements:** Multiple spot sizes (`Bike`, `Car`, `Truck`), issue ticket on entry, calculate fee on exit using swappable pricing rules, notify display boards when free spots change.

| Requirement | Pattern Used | Class |
| :--- | :--- | :--- |
| Single shared parking lot controller | **Singleton** | `ParkingLot` |
| Create right vehicle type from input | **Factory** | `VehicleFactory` |
| Swap hourly vs. weekend pricing rules | **Strategy** | `IPricingStrategy` |
| Update display boards when spots change | **Observer** | `FreeSpotsChanged` event |
| Simple entry/exit methods hiding internals | **Facade** | `ParkingLot.Park()` / `Exit()` |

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
    public bool IsFree { get; internal set; } = true; // Only ParkingLot mutates this, always under its lock
}

public sealed record Ticket(Guid Id, Vehicle Vehicle, ParkingSpot Spot, DateTime EntryTimeUtc);

// 3. Singleton + Observer + Facade (Thread-Safe)
// A static Singleton is shown because LLD interviewers expect it. In a real app, register it with
// AddSingleton<ParkingLot>() instead (see "When NOT to Use" under Singleton).
public sealed class ParkingLot
{
    private static readonly Lazy<ParkingLot> _instance = new(() => new ParkingLot());
    public static ParkingLot Instance => _instance.Value;

    private readonly object _syncLock = new();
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

        // Fire observer event OUTSIDE the lock to prevent deadlocks!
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

**Senior Bonus Talking Points:**
* Firing `FreeSpotsChanged?.Invoke(...)` **outside** the `lock` avoids deadlocks if a UI listener acquires its own lock.
* Injecting .NET 8's `TimeProvider` instead of calling `DateTime.UtcNow` directly makes parking fee calculations 100% deterministic in unit tests.
* **Event ordering:** events raised outside the lock can reach listeners out of order (Thread A's count of 5 arriving after Thread B's 4), so a display board can show a stale value. Fix with a sequence number or by publishing through a single-reader `Channel<int>`.
* **Subscriber failures:** an exception in a handler propagates into `Park()` *after* state has already changed. Isolate handlers (see the Observer Q&A) or publish asynchronously.
* **Performance:** `FirstOrDefault` and `Count` are O(n) per call. At scale, keep a free-spot `Queue<ParkingSpot>` per vehicle type plus a counter for O(1) allocation.
* **Spot matching:** the example requires an exact vehicle/spot match for simplicity. Real lots let a bike use a larger spot, so make the fit rule part of a strategy.
* **Encapsulation:** `IsFree` has an `internal` setter and `Ticket` exposes its `Spot`. Better still, keep spots private and expose read-only snapshots so callers can't bypass the lock.

---

## Rapid-Fire Interview Scenario Questions

1. **You need to support Credit Card, PayPal, and UPI payments, with more coming later. Which pattern?**

   **Strategy** (`IPaymentStrategy`), resolved via .NET keyed DI (`[FromKeyedServices]`), paired with **Adapter** to wrap third-party gateway SDKs.

2. **How do you add logging and Redis caching to an existing `IOrderRepository` without modifying it?**

   **Decorator** (`LoggingRepo` wrapping `CachingRepo` wrapping `SqlRepo`), registered via Scrutor `.Decorate()`.

3. **When an order ships, send an email, SMS, and push notification inside the same app. Which pattern?**

   **Observer** (C# `event` or MediatR `INotification`). Across microservices, use a **Message Broker** (RabbitMQ / Service Bus).

4. **Your app must integrate with a legacy SOAP/SDK client that has ugly method names and string parameters. Pattern?**

   **Adapter** implementing your clean domain interface (`IShippingClient`).

5. **An order moves through `New → Paid → Shipped → Delivered`, and `Cancel()` is only allowed before shipping. Pattern?**

   **State** pattern (or the `Stateless` NuGet package / MassTransit state machine).

6. **Implement Undo/Redo in a text editor or queue background jobs. Pattern?**

   **Command** pattern with Undo and Redo stacks.

7. **How does ASP.NET Core middleware use design patterns?**

   Primarily **Chain of Responsibility** (any middleware can short-circuit and return `401`/`429` without calling `next`), with **Decorator**-like wrapping because each middleware can run code before and after `next`. Calling it a pure Decorator is debatable, so be ready to justify the wording.

8. **When should you NOT use a design pattern?**

   When the requirement is simple and has only one implementation (**YAGNI**). Patterns add indirection—introduce them when a second or third variation actually appears.

9. **Ten services call each other directly and the coupling is unmanageable. Pattern?**

   **Mediator**: route interactions through one coordinator (MediatR-style handlers or a message hub). Watch out for the mediator turning into a God class.

10. **Do you need a Repository on top of EF Core?**

    Not by default: `DbSet<T>` already behaves like a repository and `DbContext` like a Unit of Work. Add one when you want domain-specific query methods, a swappable persistence layer, or tests that don't touch EF. Avoid generic pass-through repositories.

---

## Final Cheat-Sheet: Pattern → SOLID Link

| Pattern | Primary SOLID Principle Served |
| :--- | :--- |
| **Strategy** | OCP, DIP |
| **Factory Method** | OCP, DIP *(a `switch`-based Simple Factory only gives SRP)* |
| **Decorator** | OCP, SRP |
| **Chain of Responsibility** | OCP, SRP |
| **Observer** | OCP, DIP |
| **Adapter** | DIP (your domain owns the interface; vendor details stay in one class) |
| **Facade** | SRP (hides subsystem complexity) |
| **Command** | SRP, OCP |
| **State** | OCP, SRP |
| **Builder** | SRP (separates construction from representation) |
| **Proxy** | SRP (separates access control from core logic) |
| **Mediator** | SRP (interaction logic in one place), loose coupling |
| **Template Method** | OCP (extend by subclassing), DRY |
| **Repository + UoW** | DIP, SRP (persistence hidden behind abstractions) |
| **Singleton** | *(Often violates DIP if static; prefer DI Singleton lifetime)* |

## Last-Day 5-Hour Revision Plan

| Time | Focus |
| :--- | :--- |
| 0:00 – 0:30 | **SOLID** (all 5 principles with C# examples) + DIP vs DI vs IoC |
| 0:30 – 1:15 | **Singleton**: all 3 thread-safe implementations, `sealed` / `volatile` explanation, and why DI lifetimes are preferred |
| 1:15 – 3:00 | **Strategy, Factory, Decorator, Observer, Adapter, State, Chain of Responsibility** (about 15 minutes each: definition, bad vs good code, one .NET example) |
| 3:00 – 3:45 | **Command, Builder, Facade, Proxy**, plus a quick pass over Mediator, Template Method, and Repository + UoW |
| 3:45 – 4:30 | **Parking Lot LLD**: sketch the design and write the core classes from memory, then list the concurrency talking points |
| 4:30 – 5:00 | All **10 Rapid-Fire Scenario Questions**, answered out loud |
