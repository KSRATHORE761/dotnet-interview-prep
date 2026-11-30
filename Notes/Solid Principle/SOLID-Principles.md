# SOLID Principles (C# / .NET)

**Format per principle:** Remember This → Bad code → Refactored code → Where you've seen it in .NET → Common mistakes → Interview Q&A.

Build on your OOP notes (encapsulation, abstraction, composition). SOLID is how you *use* them to keep code easy to change.

| # | Principle | One-liner |
|---|-----------|-----------|
| S | Single Responsibility | A class has one reason to change |
| O | Open/Closed | Add behavior by adding code, not editing old code |
| L | Liskov Substitution | A subtype must work anywhere its parent works |
| I | Interface Segregation | Many small interfaces beat one fat one |
| D | Dependency Inversion | Depend on abstractions, not concrete classes |

---

## 1. Single Responsibility Principle (SRP)

### Remember This
**Analogy:** A restaurant doesn't have the chef also take orders, wash dishes and do the accounts. Each role changes for a different reason.

**One-line answer:** A class should have only one reason to change, meaning it serves one actor/concern.

### Bad code
`OrderService` validates, saves to the DB and sends email. A change in validation rules, DB, or email provider all force edits to this one class.

```csharp
public class OrderService
{
    public void PlaceOrder(Order order)
    {
        // 1. validation
        if (order.Items.Count == 0) throw new ArgumentException("Empty order");
        if (order.Total <= 0) throw new ArgumentException("Invalid total");

        // 2. persistence
        using var conn = new SqlConnection("Server=...;");
        conn.Open();
        var cmd = new SqlCommand("INSERT INTO Orders ...", conn);
        cmd.ExecuteNonQuery();

        // 3. notification
        var smtp = new SmtpClient("smtp.company.com");
        smtp.Send("shop@company.com", order.CustomerEmail, "Order placed", "Thanks!");
    }
}
```

### Refactored code
Each class has one job. `OrderService` only orchestrates.

```csharp
public class OrderValidator
{
    public void Validate(Order order)
    {
        if (order.Items.Count == 0) throw new ArgumentException("Empty order");
        if (order.Total <= 0) throw new ArgumentException("Invalid total");
    }
}

public interface IOrderRepository { void Save(Order order); }
public class SqlOrderRepository : IOrderRepository
{
    public void Save(Order order) { /* INSERT INTO Orders ... */ }
}

public interface IEmailSender { void Send(string to, string subject, string body); }
public class SmtpEmailSender : IEmailSender
{
    public void Send(string to, string subject, string body) { /* SMTP */ }
}

public class OrderService
{
    private readonly OrderValidator _validator;
    private readonly IOrderRepository _repo;
    private readonly IEmailSender _email;

    public OrderService(OrderValidator validator, IOrderRepository repo, IEmailSender email)
        => (_validator, _repo, _email) = (validator, repo, email);

    public void PlaceOrder(Order order)
    {
        _validator.Validate(order);
        _repo.Save(order);
        _email.Send(order.CustomerEmail, "Order placed", "Thanks!");
    }
}
```

### Where you've seen it in .NET
- ASP.NET Core separates **Controller** (HTTP), **Service** (business logic), **Repository/DbContext** (data).
- `ILogger`, `IConfiguration`, `IOptions<T>`: each does one thing.
- FluentValidation validators are separate from the models they validate.

### Common mistakes
- Treating SRP as "one method per class". It's about *reasons to change*, not size.
- Over-splitting into dozens of tiny classes for a 20-line app.
- Confusing it with cohesion: things that change together should stay together.

### Interview Q&A
**Q: How do you spot an SRP violation?**
A: The class name needs "And"/"Manager"/"Helper", it imports unrelated namespaces (SQL + SMTP), or one feature request touches it for unrelated reasons.

**Q: Isn't `OrderService` still doing three things?**
A: It *coordinates* three collaborators. Its single reason to change is "the order-placement workflow changes".

**Q: How does SRP help testing?**
A: Small classes with injected collaborators can be unit tested with mocks, without a DB or SMTP server.

---

## 2. Open/Closed Principle (OCP)

### Remember This
**Analogy:** A power strip. You plug in new devices (extension) without rewiring the wall (modification).

**One-line answer:** Classes should be open for extension but closed for modification: add new behavior by adding new code, not editing tested code.

### Bad code
Every new customer type means editing the method (and risking regressions).

```csharp
public class DiscountCalculator
{
    public decimal Calculate(string customerType, decimal amount)
    {
        if (customerType == "Regular") return amount * 0.05m;
        else if (customerType == "Premium") return amount * 0.10m;
        else if (customerType == "VIP") return amount * 0.20m;
        // new type? edit this method again...
        return 0;
    }
}
```

### Refactored code
New customer type = new class. `DiscountCalculator` never changes.

```csharp
public interface IDiscountRule
{
    string CustomerType { get; }
    decimal Apply(decimal amount);
}

public class RegularDiscount : IDiscountRule
{
    public string CustomerType => "Regular";
    public decimal Apply(decimal amount) => amount * 0.05m;
}
public class PremiumDiscount : IDiscountRule
{
    public string CustomerType => "Premium";
    public decimal Apply(decimal amount) => amount * 0.10m;
}
public class VipDiscount : IDiscountRule
{
    public string CustomerType => "VIP";
    public decimal Apply(decimal amount) => amount * 0.20m;
}

public class DiscountCalculator
{
    private readonly IEnumerable<IDiscountRule> _rules;
    public DiscountCalculator(IEnumerable<IDiscountRule> rules) => _rules = rules;

    public decimal Calculate(string customerType, decimal amount)
        => _rules.FirstOrDefault(r => r.CustomerType == customerType)?.Apply(amount) ?? 0;
}

// Program.cs: adding a new rule is one line, no other file changes
builder.Services.AddSingleton<IDiscountRule, RegularDiscount>();
builder.Services.AddSingleton<IDiscountRule, PremiumDiscount>();
builder.Services.AddSingleton<IDiscountRule, VipDiscount>();
builder.Services.AddSingleton<DiscountCalculator>();
```

### Where you've seen it in .NET
- **Middleware pipeline**: add `app.UseXyz()` without changing the framework.
- **`IEnumerable<T>` injection** of multiple implementations.
- **Extension methods** extend types you can't modify.
- **Filters / model binders / `IValidatableObject`**: plug-in points.

### Common mistakes
- Making everything extensible "just in case". Apply OCP after the *second or third* variation shows up, not before.
- Using `switch` on type and calling it done. The fix is polymorphism.
- Thinking "closed" means never touching the file; bug fixes are fine.

### Interview Q&A
**Q: Which patterns implement OCP?**
A: Strategy, Decorator, Factory, Template Method, Observer.

**Q: Is an `if/else` always an OCP violation?**
A: No. A stable two-branch condition is fine. It's a violation when the chain grows with each new *type* of thing.

**Q: How does DI help OCP?**
A: You swap or add implementations in the composition root without editing consumers.

---

## 3. Liskov Substitution Principle (LSP)

### Remember This
**Analogy:** If a recipe says "use any *battery*", a dead or exploding battery breaks the promise even though it is shaped like one.

**One-line answer:** Objects of a subclass must be usable wherever the base class is expected, without breaking correctness.

### Bad code
`Penguin` inherits `Fly()` and has to break the contract.

```csharp
public class Bird
{
    public virtual void Fly() => Console.WriteLine("Flying");
}

public class Sparrow : Bird { }

public class Penguin : Bird
{
    public override void Fly() => throw new NotSupportedException("Penguins can't fly");
}

void MakeBirdsFly(List<Bird> birds)
{
    foreach (var b in birds) b.Fly();   // crashes when it meets a Penguin
}
```

Other classic: `Square : Rectangle` where setting `Width` also changes `Height`, which breaks callers that assume independence.

### Refactored code
Don't promise what not every subtype can deliver. Split the abstraction.

```csharp
public abstract class Bird
{
    public abstract void Eat();
}

public interface IFlyable { void Fly(); }

public class Sparrow : Bird, IFlyable
{
    public override void Eat() { }
    public void Fly() => Console.WriteLine("Flying");
}

public class Penguin : Bird
{
    public override void Eat() { }
    public void Swim() { }
}

void MakeFlyersFly(IEnumerable<IFlyable> flyers)
{
    foreach (var f in flyers) f.Fly();   // safe for everything in the list
}
```

### Rules of thumb (the "contract" rules)
- Subclass must **not strengthen preconditions** (demand more from callers).
- Subclass must **not weaken postconditions** (return/guarantee less).
- Subclass must **not throw new exception types** the parent doesn't.
- Invariants of the parent must be preserved.

### Where you've seen it in .NET
- `Stream` subclasses where `CanWrite == false` and `Write` throws is a *known* LSP smell; the framework works around it with `CanRead/CanWrite/CanSeek` flags.
- `ReadOnlyCollection<T>` implementing `IList<T>` but throwing on `Add` (a documented LSP violation). `IReadOnlyList<T>` is the cleaner design.
- Arrays are covariant (`object[] a = new string[1]; a[0] = 1;` throws `ArrayTypeMismatchException`).

### Common mistakes
- Using inheritance for "is-a in real life" rather than "behaves-as-a". Prefer composition when behavior differs.
- Overrides that throw `NotImplementedException`/`NotSupportedException`.
- Type checks (`if (x is Penguin)`) in client code; a sign substitution doesn't work.

### Interview Q&A
**Q: Give a quick LSP test.**
A: Replace a parent with each child in existing code. If you need `is`/casts or new `try/catch`, it violates LSP.

**Q: Square/Rectangle: why is it wrong?**
A: A `Rectangle` promises width and height are independent. `Square` breaks that, so code like `r.Width = 5; r.Height = 4; Assert(r.Area == 20)` fails.

**Q: What's the fix when LSP is violated?**
A: Re-model: smaller interfaces, composition over inheritance, or make the types immutable/separate.

---

## 4. Interface Segregation Principle (ISP)

### Remember This
**Analogy:** A TV remote with 80 buttons when you only use 5. Better: a simple remote per device.

**One-line answer:** Clients shouldn't be forced to depend on methods they don't use. Prefer small, role-specific interfaces.

### Bad code
`Robot` is forced to implement `Eat` and `Sleep` with empty/throwing methods.

```csharp
public interface IWorker
{
    void Work();
    void Eat();
    void Sleep();
}

public class Human : IWorker
{
    public void Work() { }
    public void Eat() { }
    public void Sleep() { }
}

public class Robot : IWorker
{
    public void Work() { }
    public void Eat()   => throw new NotImplementedException();
    public void Sleep() => throw new NotImplementedException();
}
```

### Refactored code
```csharp
public interface IWorkable { void Work(); }
public interface IFeedable { void Eat(); }
public interface ISleepable { void Sleep(); }

public class Human : IWorkable, IFeedable, ISleepable
{
    public void Work() { }
    public void Eat() { }
    public void Sleep() { }
}

public class Robot : IWorkable
{
    public void Work() { }
}
```

Real-world version: a fat `IRepository<T>` with `GetAll/Add/Update/Delete`. A reporting class that only reads should depend on `IReadRepository<T>`.

```csharp
public interface IReadRepository<T>  { T? GetById(int id); IEnumerable<T> GetAll(); }
public interface IWriteRepository<T> { void Add(T e); void Update(T e); void Delete(int id); }
public interface IRepository<T> : IReadRepository<T>, IWriteRepository<T> { }
```

### Where you've seen it in .NET
- `IEnumerable<T>` → `ICollection<T>` → `IList<T>`; `IReadOnlyList<T>`: layered, small contracts.
- `IDisposable`, `IComparable<T>`, `IEquatable<T>`: single-purpose.
- `IAsyncDisposable`, `IHostedService`: focused roles.
- Take `IEnumerable<T>` as a parameter instead of `List<T>`.

### Common mistakes
- Splitting to one method per interface. Group methods that change/are used together.
- Fixing it with empty or `NotImplemented` methods instead of splitting.
- Making a "god" `IService` for the whole feature.

### Interview Q&A
**Q: How is ISP related to SRP?**
A: SRP is about classes having one reason to change; ISP is about *interfaces* being shaped to what each client needs.

**Q: ISP vs LSP?**
A: Fat interfaces push implementers into stub methods that throw, which is an LSP violation. ISP prevents that.

**Q: Does ISP mean interfaces should have one method?**
A: No. It means each interface represents one cohesive role.

---

## 5. Dependency Inversion Principle (DIP)

### Remember This
**Analogy:** A lamp doesn't hard-wire itself to the power station; it has a standard plug (abstraction). The wall socket and the lamp both depend on the plug standard.

**One-line answer:** High-level modules shouldn't depend on low-level modules; both should depend on abstractions. Abstractions shouldn't depend on details.

### Bad code
The class creates its own dependency with `new`, so it's tied to SQL, can't be unit-tested, and can't be swapped.

```csharp
public class OrderService
{
    private readonly SqlOrderRepository _repo = new SqlOrderRepository();
    private readonly SmtpEmailSender _email = new SmtpEmailSender();

    public void PlaceOrder(Order order)
    {
        _repo.Save(order);
        _email.Send(order.CustomerEmail, "Order placed", "Thanks!");
    }
}
```

### Refactored code (abstraction + constructor injection)
```csharp
public interface IOrderRepository { void Save(Order order); }
public interface IEmailSender     { void Send(string to, string subject, string body); }

public class OrderService
{
    private readonly IOrderRepository _repo;
    private readonly IEmailSender _email;

    public OrderService(IOrderRepository repo, IEmailSender email)
    {
        _repo = repo;
        _email = email;
    }

    public void PlaceOrder(Order order)
    {
        _repo.Save(order);
        _email.Send(order.CustomerEmail, "Order placed", "Thanks!");
    }
}

// Test: no DB, no SMTP
var service = new OrderService(new FakeRepo(), new FakeEmail());
```

### Then DI (the tool that wires it up)
**DIP** is the *principle* (depend on abstractions). **Dependency Injection** is the *technique* (someone else gives you the dependencies). **IoC container** is the *tool* (ASP.NET Core's built-in one).

```csharp
// Program.cs (composition root, the only place that knows concrete types)
builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<OrderService>();
```

| Lifetime | Meaning | Typical use |
|----------|---------|-------------|
| Transient | New instance every time | Lightweight, stateless services |
| Scoped | One per HTTP request | `DbContext`, repositories |
| Singleton | One for app lifetime | Caches, config, `HttpClient` factory |

**Captive dependency bug:** a Singleton must not depend on a Scoped service (the scoped one gets "captured" and lives too long).

### Where you've seen it in .NET
- The entire ASP.NET Core DI system: `IServiceCollection`, constructor injection in controllers.
- `ILogger<T>`, `IConfiguration`, `IOptions<T>`, `IHttpClientFactory`.
- EF Core: your code depends on `DbContext` options/providers, not on SQL Server directly.

### Common mistakes
- **Service Locator** (`serviceProvider.GetService<T>()` inside classes). It hides dependencies; prefer constructor injection.
- An interface with exactly one implementation created purely "for DI", with no reason to abstract. Valid reason: testing, swapping, or layering.
- Constructor with 8+ parameters: a sign of SRP violation, not a DI problem.
- Newing up things in the constructor anyway.
- Abstraction shaped like the implementation (`ISqlRepository`) instead of shaped by what the client needs.

### Interview Q&A
**Q: DIP vs DI vs IoC?**
A: DIP = design principle. IoC = the framework controls creation/flow. DI = a way to implement IoC by injecting dependencies (constructor, property, method).

**Q: Why constructor injection over property injection?**
A: Dependencies are explicit and required; the object can't exist in an invalid state; easier to test.

**Q: Where do interfaces live?**
A: Owned by the *high-level* module (the consumer), which is the "inversion". The low-level module implements it.

**Q: How does DI relate to SOLID?**
A: DI is the mechanism that makes DIP practical, and it enables OCP (swap implementations), SRP (small, focused collaborators), and testing.

---

## Final cheat-sheet

| Smell in code | Violated principle | Typical fix |
|---------------|--------------------|-------------|
| Class does validate + save + email | SRP | Split by responsibility |
| Growing `if/else` or `switch` on type | OCP | Strategy / polymorphism |
| Override throws `NotSupportedException` | LSP | Re-model hierarchy, smaller interfaces |
| Empty/`NotImplemented` interface methods | ISP | Split the interface |
| `new` of collaborators inside a class | DIP | Interface + constructor injection |

## Rapid-fire interview round
1. **Which principle do most patterns serve?** OCP and DIP.
2. **Can you violate SOLID on purpose?** Yes, for small, stable code; explain the trade-off (YAGNI).
3. **What's wrong with a static helper class that sends email?** Hidden dependency, hard to mock (DIP/SRP).
4. **Review this controller that queries `DbContext` directly and formats emails.** SRP + DIP.
5. **How do you make code OCP-friendly in .NET?** Interfaces + DI + `IEnumerable<T>` registration or strategy/decorator.
