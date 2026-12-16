# Decorator Pattern Practice (C# Console Project)

A small console project to practice the **Decorator pattern** by adding logging and caching around an order repository without touching the repository itself.

---

## 1. What you will learn

- Why mixing logging, caching, and data access in one class is a problem
- How a decorator implements the **same interface** as the thing it wraps and also **holds** one
- How to stack decorators, and why **the order matters**
- The textbook (GoF) coffee example interviewers love
- How this relates to real .NET code (`Stream` wrappers, middleware, Scrutor, DI)

---

## 2. Setup

```bash
dotnet new console -n DecoratorPractice
cd DecoratorPractice
```

Requires .NET 8 or later (primary constructors).

```bash
dotnet run
```

---

## 3. Project structure

```
DecoratorPractice/
├── Program.cs                   // Runs all demos
├── Order.cs                     // Simple record
├── BadOrderRepository.cs        // The problem: everything in one class
├── IOrderRepository.cs          // The shared interface
├── SqlOrderRepository.cs        // The real component (simulated DB)
├── LoggingOrderRepository.cs    // Decorator 1
├── CachingOrderRepository.cs    // Decorator 2
├── IBeverage.cs                 // Textbook interface
├── Espresso.cs                  // Textbook concrete component
├── BeverageDecorator.cs         // Textbook abstract decorator
└── Toppings.cs                  // Milk and Sugar decorators
```

All files share the global namespace (no `namespace` declaration), so no `using` statements are needed between them.

---

## 4. What we code (the pieces)

1. `Order`: the data
2. `BadOrderRepository`: logging, caching, and DB access mixed together
3. `IOrderRepository`: the interface everyone shares
4. `SqlOrderRepository`: the real component
5. `LoggingOrderRepository`: first decorator
6. `CachingOrderRepository`: second decorator
7. Stacking decorators and reversing their order
8. Textbook version: `IBeverage`, `Espresso`, `BeverageDecorator`, `Milk`, `Sugar` (optional)
9. `Program.cs`: the code that runs everything

## 5. Proper order to code them

| Step | Code this | Why now |
| :--- | :--- | :--- |
| 1 | `Order` + `BadOrderRepository` | Run it and feel the problem: one class doing three jobs. |
| 2 | `IOrderRepository` | The contract that real component and decorators will all share. |
| 3 | `SqlOrderRepository` | Only data access. No logging, no caching. |
| 4 | `LoggingOrderRepository` | Same interface, holds an `inner`, logs before and after. |
| 5 | `Program.cs` (Parts 2 and 3) | Compare the plain repository with the logged one. |
| 6 | `CachingOrderRepository` | Second decorator. Short-circuits on a hit. |
| 7 | `Program.cs` (Parts 4 and 5) | Stack both, then reverse them and watch the output change. |
| 8 | Textbook coffee classes (optional) | Quick read or quick type. Same idea with `Cost`. |
| 9 | Exercises | Timing, retry, DI, tests. |

---

## 6. The code

### Order.cs

```csharp
public record Order(int Id, string Customer, decimal Total);
```

### BadOrderRepository.cs

```csharp
public class BadOrderRepository
{
    private readonly Dictionary<int, Order> _cache = new();

    public Order? Get(int id)
    {
        Console.WriteLine($"[Log] Get({id}) called");                 // Logging concern

        if (_cache.TryGetValue(id, out var cached))                  // Caching concern
        {
            Console.WriteLine("[Cache] HIT");
            return cached;
        }

        Console.WriteLine($"[DB] Loading order {id}");               // Data access concern
        var order = id == 1 ? new Order(1, "Asha", 1200m) : null;

        if (order is not null) _cache[id] = order;
        return order;

        // Three responsibilities in one class. Want logging WITHOUT caching?
        // Want to reorder them? You have to edit this class (or create subclass combinations).
    }
}
```

### IOrderRepository.cs

```csharp
public interface IOrderRepository
{
    Order? Get(int id);
}
```

### SqlOrderRepository.cs (the real component)

```csharp
public class SqlOrderRepository : IOrderRepository
{
    public Order? Get(int id)
    {
        Console.WriteLine($"[DB] Loading order {id}");

        return id switch
        {
            1 => new Order(1, "Asha", 1200m),
            2 => new Order(2, "Ravi", 800m),
            _ => null
        };
    }
}
```

### LoggingOrderRepository.cs (Decorator 1)

```csharp
public class LoggingOrderRepository(IOrderRepository inner) : IOrderRepository
{
    public Order? Get(int id)
    {
        Console.WriteLine($"[Log] Get({id}) called");

        var order = inner.Get(id);                                   // Delegate to the wrapped object

        Console.WriteLine($"[Log] Get({id}) returned {(order is null ? "null" : "an order")}");
        return order;
    }
}
```

### CachingOrderRepository.cs (Decorator 2)

```csharp
public class CachingOrderRepository(IOrderRepository inner) : IOrderRepository
{
    private readonly Dictionary<int, Order> _cache = new();

    public Order? Get(int id)
    {
        if (_cache.TryGetValue(id, out var cached))
        {
            Console.WriteLine($"[Cache] HIT for {id}");
            return cached;                                           // Short-circuit: inner is NOT called
        }

        Console.WriteLine($"[Cache] MISS for {id}");
        var order = inner.Get(id);

        if (order is not null) _cache[id] = order;                   // Don't cache "not found"
        return order;
    }
}
```

### IBeverage.cs (textbook, optional)

```csharp
public interface IBeverage
{
    string Description { get; }
    decimal Cost { get; }
}
```

### Espresso.cs (textbook, optional)

```csharp
public class Espresso : IBeverage
{
    public string Description => "Espresso";
    public decimal Cost => 100m;
}
```

### BeverageDecorator.cs (textbook, optional)

```csharp
// Base decorator: implements the interface AND holds one. Subclasses override what they change.
public abstract class BeverageDecorator(IBeverage inner) : IBeverage
{
    public virtual string Description => inner.Description;
    public virtual decimal Cost => inner.Cost;
}
```

### Toppings.cs (textbook, optional)

```csharp
public class Milk(IBeverage inner) : BeverageDecorator(inner)
{
    public override string Description => $"{base.Description} + Milk";
    public override decimal Cost => base.Cost + 20m;
}

public class Sugar(IBeverage inner) : BeverageDecorator(inner)
{
    public override string Description => $"{base.Description} + Sugar";
    public override decimal Cost => base.Cost + 10m;
}
```

### Program.cs

```csharp
// =====================================================
// PART 1: BAD CODE (three responsibilities in one class)
// =====================================================
Console.WriteLine("=== 1. BAD: everything in one class ===");
var bad = new BadOrderRepository();
Show(bad.Get(1));
Show(bad.Get(1));

// =====================================================
// PART 2: PLAIN REPOSITORY (no extras)
// =====================================================
Console.WriteLine("\n=== 2. Plain repository ===");
IOrderRepository plain = new SqlOrderRepository();
Show(plain.Get(1));
Show(plain.Get(1));    // Hits the DB again

// =====================================================
// PART 3: ONE DECORATOR (logging)
// =====================================================
Console.WriteLine("\n=== 3. Wrap with logging ===");
IOrderRepository logged = new LoggingOrderRepository(new SqlOrderRepository());
Show(logged.Get(2));

// =====================================================
// PART 4: STACK DECORATORS: Logging(Caching(Sql))
// Logging is the OUTERMOST layer, so it sees every call, including cache hits.
// =====================================================
Console.WriteLine("\n=== 4. Stack: Logging(Caching(Sql)) ===");
IOrderRepository stacked = new LoggingOrderRepository(
                               new CachingOrderRepository(
                                   new SqlOrderRepository()));
Show(stacked.Get(1));
Show(stacked.Get(1));
Show(stacked.Get(99));

// =====================================================
// PART 5: ORDER MATTERS: Caching(Logging(Sql))
// Logging is now INSIDE the cache, so it only sees calls that miss.
// =====================================================
Console.WriteLine("\n=== 5. Reverse: Caching(Logging(Sql)) ===");
IOrderRepository reversed = new CachingOrderRepository(
                                new LoggingOrderRepository(
                                    new SqlOrderRepository()));
Show(reversed.Get(1));
Show(reversed.Get(1));

// =====================================================
// PART 6 (OPTIONAL): TEXTBOOK COFFEE DECORATORS
// =====================================================
Console.WriteLine("\n=== 6. Textbook: coffee ===");
IBeverage drink = new Espresso();
drink = new Milk(drink);
drink = new Sugar(drink);
drink = new Milk(drink);      // Same decorator can be applied twice
Console.WriteLine($"{drink.Description}: {drink.Cost:F2}");

// ---------- helper ----------
static void Show(Order? order) =>
    Console.WriteLine(order is null
        ? "-> not found"
        : $"-> Order {order.Id}: {order.Customer}, {order.Total:F2}");
```

---

## 7. Expected output

```
=== 1. BAD: everything in one class ===
[Log] Get(1) called
[DB] Loading order 1
-> Order 1: Asha, 1200.00
[Log] Get(1) called
[Cache] HIT
-> Order 1: Asha, 1200.00

=== 2. Plain repository ===
[DB] Loading order 1
-> Order 1: Asha, 1200.00
[DB] Loading order 1
-> Order 1: Asha, 1200.00

=== 3. Wrap with logging ===
[Log] Get(2) called
[DB] Loading order 2
[Log] Get(2) returned an order
-> Order 2: Ravi, 800.00

=== 4. Stack: Logging(Caching(Sql)) ===
[Log] Get(1) called
[Cache] MISS for 1
[DB] Loading order 1
[Log] Get(1) returned an order
-> Order 1: Asha, 1200.00
[Log] Get(1) called
[Cache] HIT for 1
[Log] Get(1) returned an order
-> Order 1: Asha, 1200.00
[Log] Get(99) called
[Cache] MISS for 99
[DB] Loading order 99
[Log] Get(99) returned null
-> not found

=== 5. Reverse: Caching(Logging(Sql)) ===
[Cache] MISS for 1
[Log] Get(1) called
[DB] Loading order 1
[Log] Get(1) returned an order
-> Order 1: Asha, 1200.00
[Cache] HIT for 1
-> Order 1: Asha, 1200.00

=== 6. Textbook: coffee ===
Espresso + Milk + Sugar + Milk: 150.00
```

---

## 8. How a decorator works, step by step

Using `CachingOrderRepository` as the example:

1. **Same interface.** `CachingOrderRepository : IOrderRepository`. To the caller it looks exactly like the real repository, so nothing on the calling side changes.
2. **It also holds one.** The constructor takes an `IOrderRepository inner`. It could be the real `SqlOrderRepository` or another decorator. It doesn't know and doesn't care.
3. **It adds behavior before and/or after the call.** Caching checks its dictionary *before* calling `inner`, and stores the result *after*. Logging prints before and after.
4. **It may short-circuit.** On a cache hit it returns immediately and never calls `inner`. That is why in Part 5 the log line disappears on the second call.
5. **It delegates the real work.** `inner.Get(id)` is where the wrapped object does its job.
6. **Composition happens at one place.** The nesting `new Logging(new Caching(new Sql()))` is built once (in `Program.cs` here, or the DI registration in a real app). Everything else just sees an `IOrderRepository`.

```
Caller → LoggingOrderRepository → CachingOrderRepository → SqlOrderRepository
         (before/after logging)   (check/store cache)       (real DB call)
```

**Remember:** same interface in, same interface out. A decorator is a wrapper that looks like the thing it wraps.

## 9. Why order matters (Parts 4 vs 5)

| Order | Logging sees | Use it when |
| :--- | :--- | :--- |
| `Logging(Caching(Sql))` | **Every** call, including cache hits | You want a complete audit of all requests |
| `Caching(Logging(Sql))` | **Only** cache misses (real DB calls) | You want to log only the expensive work |

The same pieces in a different order give different behavior. Interviewers like this question.

---

## 10. Decorator vs. similar patterns

| | Decorator | Proxy | Adapter | Inheritance |
| :--- | :--- | :--- | :--- | :--- |
| **Interface** | Same as wrapped | Same as wrapped | **Different** (converts one to another) | Same |
| **Purpose** | Add behavior | Control access (lazy load, auth, remote) | Make incompatible interfaces work | Extend a class |
| **Composable at runtime** | Yes, stackable | Usually one layer | Usually one layer | No (fixed at compile time) |

Why not inheritance? With subclasses you would need `CachedOrderRepository`, `LoggedOrderRepository`, and `CachedLoggedOrderRepository`, and the count doubles with every new feature. Decorators combine at runtime.

---

## 11. Where you've seen it in .NET

- `Stream` wrappers: `new GZipStream(new BufferedStream(fileStream), CompressionMode.Compress)`
- ASP.NET Core middleware (decorator-*like* wrapping; it is primarily Chain of Responsibility)
- `DelegatingHandler` for `HttpClient`
- MediatR pipeline behaviors
- **Scrutor** `services.Decorate<IOrderRepository, CachingOrderRepository>()` for DI

---

## 12. Common pitfalls

- **Breaking the contract.** A decorator must behave like the interface promises. A cache that returns stale data silently, or a decorator that swallows exceptions, surprises callers.
- **Too many layers.** Five nested decorators are hard to debug. Keep stacks short and name them clearly.
- **Identity checks.** `repo is SqlOrderRepository` fails once it is wrapped. Code against the interface only.
- **Order bugs.** Retry outside vs. inside caching, or auth outside vs. inside logging, changes behavior (see Part 9).
- **Shared state.** A caching decorator with a plain `Dictionary` is not thread-safe. Use `ConcurrentDictionary` or `IMemoryCache` in real code.
- **Cache invalidation.** This example never expires entries. Real caches need a time limit or invalidation.
- **Disposal.** If the inner object is `IDisposable`, decide who disposes it.

---

## 13. Practice exercises

Try each one before looking anything up.

1. **Timing decorator.** Add `TimingOrderRepository` that uses `Stopwatch` and prints elapsed milliseconds. Slot it into the stack without editing any existing class.
2. **Retry decorator.** Make a flaky repository that throws twice and then succeeds. Write `RetryOrderRepository` that retries up to 3 times.
3. **Cache expiry.** Add a time-to-live to `CachingOrderRepository` (inject `TimeProvider` so you can test it).
4. **Thread safety.** Replace the dictionary with `ConcurrentDictionary` and explain why.
5. **DI registration.** Use `Microsoft.Extensions.DependencyInjection` and register the chain with a factory lambda:
   `services.AddSingleton<IOrderRepository>(sp => new LoggingOrderRepository(new CachingOrderRepository(new SqlOrderRepository())))`.
6. **Scrutor.** Install the `Scrutor` package and replace the lambda with `.Decorate<IOrderRepository, CachingOrderRepository>()`. Check which `Decorate` call ends up outermost.
7. **Test the cache.** Write a fake inner repository that counts calls and assert that two `Get(1)` calls reach it only once.
8. **Async version.** Change the interface to `Task<Order?> GetAsync(int id)` and update all decorators.
9. **Add `ExtraShot`.** In the coffee example, add a decorator that adds 50 and check the new total without editing `Milk` or `Sugar`.

---

## 14. Interview questions to answer out loud

**Q: What is the Decorator pattern?**
A: A structural pattern that adds behavior to an object by wrapping it in another object that implements the same interface, without modifying the original class or using inheritance.

**Q: Decorator vs. inheritance?**
A: Inheritance fixes behavior at compile time and leads to class explosion for combinations. Decorators are composed at runtime and can be stacked in any order.

**Q: Decorator vs. Proxy?**
A: Both wrap an object with the same interface. A decorator **adds behavior** (logging, caching). A proxy **controls access** (lazy loading, authorization, remote calls).

**Q: Decorator vs. Adapter?**
A: A decorator keeps the same interface and adds behavior. An adapter changes the interface so incompatible code can work together.

**Q: Does the order of decorators matter?**
A: Yes. `Logging(Caching(x))` logs every call, while `Caching(Logging(x))` logs only cache misses.

**Q: Where is Decorator used in .NET?**
A: `Stream` wrappers (`GZipStream`, `BufferedStream`), `DelegatingHandler`, MediatR pipeline behaviors, and Scrutor's `Decorate`. Middleware is decorator-like but is mainly Chain of Responsibility.

**Q: Which SOLID principles does Decorator serve?**
A: OCP (add behavior without editing the original class), SRP (each decorator has one job), and DIP (everything depends on the interface).

**Q: When would you not use Decorator?**
A: When there is only one extra behavior and it will never change (a simple method is enough), or when the interface is huge, because every decorator must forward every member.

---

## 15. Quick checklist

- [ ] `BadOrderRepository` mixes three concerns, and I understand why that hurts
- [ ] `SqlOrderRepository` does only data access
- [ ] Every decorator implements the same interface and holds an `inner`
- [ ] Caching short-circuits on a hit and skips the inner call
- [ ] I can explain why Part 4 and Part 5 print different output
- [ ] I can explain Decorator vs. Proxy vs. Adapter
- [ ] I can name three real .NET examples of Decorator