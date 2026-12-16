# Observer Pattern Practice (C# Console Project)

A small console project to practice the **Observer pattern** with a stock ticker that notifies a mobile app, an email alert, and a logger whenever a price changes.

---

## 1. What you will learn

- Why hard-coding "who gets notified" inside the publisher is a problem
- How C# **events** (`event EventHandler<T>`) implement Observer
- Subscribing and unsubscribing (`+=` / `-=`)
- Why an exception in one handler can stop the others, and how to isolate handlers
- The **textbook (GoF) version** with `IObserver`-style interfaces, and how it compares to events
- The classic **memory leak** trap

---

## 2. Setup

```bash
dotnet new console -n ObserverPractice
cd ObserverPractice
```

Requires .NET 8 or later (primary constructors, collection expressions).

```bash
dotnet run
```

---

## 3. Project structure

```
ObserverPractice/
├── Program.cs                  // Runs all demos
├── BadStockTicker.cs           // The problem: hard-coded notifications
├── PriceChangedEventArgs.cs    // Event data
├── StockTicker.cs              // Subject (publisher) using a C# event
├── MobileApp.cs                // Observer 1
├── EmailAlert.cs               // Observer 2 (only big moves)
├── PriceLogger.cs              // Observer 3
├── FaultyObserver.cs           // Observer that throws (for the isolation demo)
├── IStockObserver.cs           // Textbook observer interface
├── ClassicTicker.cs            // Textbook subject with Attach/Detach/Notify
└── ConsoleDisplay.cs           // Textbook observer implementation
```

All files share the global namespace (no `namespace` declaration), so no `using` statements are needed between them.

---

## 4. What we code (the pieces)

1. `BadStockTicker`: notifications hard-coded inside the publisher
2. `PriceChangedEventArgs`: the data sent to observers
3. `StockTicker`: the subject, exposing a `PriceChanged` event
4. Observers: `MobileApp`, `EmailAlert`, `PriceLogger`
5. Subscribe / unsubscribe demo
6. `FaultyObserver` and handler isolation
7. Textbook version: `IStockObserver`, `ClassicTicker`, `ConsoleDisplay`
8. `Program.cs`: the code that runs everything

## 5. Proper order to code them

| Step | Code this | Why now |
| :--- | :--- | :--- |
| 1 | `BadStockTicker` | Run it and feel the problem: adding an SMS alert means editing the ticker. |
| 2 | `PriceChangedEventArgs` | The event needs a payload type. |
| 3 | `StockTicker` | Start with a plain `PriceChanged?.Invoke(this, e)`. |
| 4 | `MobileApp`, `EmailAlert`, `PriceLogger` | One at a time. Each is just a class with a handler method. |
| 5 | `Program.cs` (Parts 2 and 3) | Subscribe with `+=`, update prices, then unsubscribe with `-=`. |
| 6 | `FaultyObserver` + upgrade `StockTicker.OnPriceChanged` | See one failing handler break the rest, then fix it. |
| 7 | `IStockObserver`, `ClassicTicker`, `ConsoleDisplay` | The textbook form. Compare it with events. |
| 8 | Exercises | New observer, memory leak, tests. |

---

## 6. The code

### BadStockTicker.cs

```csharp
public class BadStockTicker
{
    public void UpdatePrice(string symbol, decimal price)
    {
        // The publisher knows every subscriber and how to call each one
        Console.WriteLine($"[Mobile] {symbol} is now {price:F2}");
        Console.WriteLine($"[Email] {symbol} is now {price:F2}");

        // Adding SMS, a logger, or a dashboard means EDITING this class.
        // Removing one for a single user is impossible without more flags.
    }
}
```

### PriceChangedEventArgs.cs

```csharp
public record PriceChangedEventArgs(string Symbol, decimal OldPrice, decimal NewPrice)
{
    public bool IsFirstPrice => OldPrice == 0;

    public decimal ChangePercent =>
        IsFirstPrice ? 0 : Math.Round((NewPrice - OldPrice) / OldPrice * 100, 2);
}
```

### StockTicker.cs (the Subject)

```csharp
public class StockTicker
{
    private readonly Dictionary<string, decimal> _prices = new();

    // 'event' means outsiders can only += and -=. Only this class can raise it.
    public event EventHandler<PriceChangedEventArgs>? PriceChanged;

    public void UpdatePrice(string symbol, decimal newPrice)
    {
        _prices.TryGetValue(symbol, out var oldPrice);   // 0 if the symbol is new

        if (oldPrice == newPrice) return;                // Nothing changed: don't notify

        _prices[symbol] = newPrice;
        OnPriceChanged(new PriceChangedEventArgs(symbol, oldPrice, newPrice));
    }

    // Step 3 starts with just:  PriceChanged?.Invoke(this, e);
    // Step 6 upgrades it to this isolated version:
    protected virtual void OnPriceChanged(PriceChangedEventArgs e)
    {
        var handlers = PriceChanged;
        if (handlers is null) return;

        foreach (EventHandler<PriceChangedEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, e);
            }
            catch (Exception ex)
            {
                // One bad observer must not stop the others
                Console.WriteLine($"[Ticker] A handler failed: {ex.Message}");
            }
        }
    }
}
```

### MobileApp.cs

```csharp
public class MobileApp(string user)
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e)
    {
        var change = e.IsFirstPrice ? "first price" : $"{e.ChangePercent:+0.##;-0.##}%";
        Console.WriteLine($"[Mobile:{user}] {e.Symbol}: {e.NewPrice:F2} ({change})");
    }
}
```

### EmailAlert.cs

```csharp
public class EmailAlert(decimal thresholdPercent)
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e)
    {
        // Only alert on big moves, and skip the very first price
        if (e.IsFirstPrice || Math.Abs(e.ChangePercent) < thresholdPercent) return;

        Console.WriteLine(
            $"[Email] ALERT: {e.Symbol} moved {e.ChangePercent:+0.##;-0.##}% ({e.OldPrice:F2} -> {e.NewPrice:F2})");
    }
}
```

### PriceLogger.cs

```csharp
public class PriceLogger(string tag = "Log")
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e) =>
        Console.WriteLine($"[{tag}] {e.Symbol} {e.OldPrice:F2} -> {e.NewPrice:F2}");
}
```

### FaultyObserver.cs

```csharp
public class FaultyObserver
{
    public void OnPriceChanged(object? sender, PriceChangedEventArgs e) =>
        throw new InvalidOperationException("Boom from FaultyObserver");
}
```

### IStockObserver.cs

```csharp
public interface IStockObserver
{
    void Update(string symbol, decimal price);
}
```

### ClassicTicker.cs (textbook subject)

```csharp
public class ClassicTicker
{
    private readonly List<IStockObserver> _observers = [];

    public void Attach(IStockObserver observer) => _observers.Add(observer);

    public void Detach(IStockObserver observer) => _observers.Remove(observer);

    public void SetPrice(string symbol, decimal price)
    {
        // Iterate over a copy: an observer may Detach itself while being notified
        foreach (var observer in _observers.ToList())
            observer.Update(symbol, price);
    }
}
```

### ConsoleDisplay.cs

```csharp
public class ConsoleDisplay(string name) : IStockObserver
{
    public void Update(string symbol, decimal price) =>
        Console.WriteLine($"[{name}] {symbol} = {price:F2}");
}
```

### Program.cs

```csharp
// =====================================================
// PART 1: BAD CODE (publisher hard-codes its subscribers)
// =====================================================
Console.WriteLine("=== 1. BAD: hard-coded notifications ===");
var bad = new BadStockTicker();
bad.UpdatePrice("INFY", 1500m);

// =====================================================
// PART 2: OBSERVER with C# events
// =====================================================
Console.WriteLine("\n=== 2. GOOD: events (subscribe with +=) ===");
var ticker = new StockTicker();
var mobile = new MobileApp("Asha");
var email  = new EmailAlert(thresholdPercent: 5m);
var logger = new PriceLogger();

ticker.PriceChanged += mobile.OnPriceChanged;
ticker.PriceChanged += email.OnPriceChanged;
ticker.PriceChanged += logger.OnPriceChanged;

ticker.UpdatePrice("INFY", 1500m);   // First price
ticker.UpdatePrice("INFY", 1530m);   // +2%
ticker.UpdatePrice("INFY", 1530m);   // No change: nobody is notified
ticker.UpdatePrice("INFY", 1650m);   // +7.84%: email alert fires

// =====================================================
// PART 3: UNSUBSCRIBE
// =====================================================
Console.WriteLine("\n=== 3. Unsubscribe (-=) ===");
ticker.PriceChanged -= mobile.OnPriceChanged;
Console.WriteLine("Asha unsubscribed from mobile updates");
ticker.UpdatePrice("INFY", 1600m);   // Mobile is silent now

// =====================================================
// PART 4: ONE FAILING OBSERVER MUST NOT BREAK THE OTHERS
// =====================================================
Console.WriteLine("\n=== 4. Handler isolation ===");
ticker.PriceChanged += new FaultyObserver().OnPriceChanged;
ticker.PriceChanged += new PriceLogger("LateLog").OnPriceChanged;   // Subscribed AFTER the faulty one
ticker.UpdatePrice("INFY", 1700m);

// =====================================================
// PART 5: TEXTBOOK (GoF) OBSERVER with interfaces
// =====================================================
Console.WriteLine("\n=== 5. Textbook: IStockObserver + Attach/Detach ===");
var classic = new ClassicTicker();
var screenA = new ConsoleDisplay("ScreenA");
var screenB = new ConsoleDisplay("ScreenB");

classic.Attach(screenA);
classic.Attach(screenB);
classic.SetPrice("TCS", 3900m);

classic.Detach(screenA);
classic.SetPrice("TCS", 3950m);
```

---

## 7. Expected output

```
=== 1. BAD: hard-coded notifications ===
[Mobile] INFY is now 1500.00
[Email] INFY is now 1500.00

=== 2. GOOD: events (subscribe with +=) ===
[Mobile:Asha] INFY: 1500.00 (first price)
[Log] INFY 0.00 -> 1500.00
[Mobile:Asha] INFY: 1530.00 (+2%)
[Log] INFY 1500.00 -> 1530.00
[Mobile:Asha] INFY: 1650.00 (+7.84%)
[Email] ALERT: INFY moved +7.84% (1530.00 -> 1650.00)
[Log] INFY 1530.00 -> 1650.00

=== 3. Unsubscribe (-=) ===
Asha unsubscribed from mobile updates
[Log] INFY 1650.00 -> 1600.00

=== 4. Handler isolation ===
[Email] ALERT: INFY moved +6.25% (1600.00 -> 1700.00)
[Log] INFY 1600.00 -> 1700.00
[Ticker] A handler failed: Boom from FaultyObserver
[LateLog] INFY 1600.00 -> 1700.00

=== 5. Textbook: IStockObserver + Attach/Detach ===
[ScreenA] TCS = 3900.00
[ScreenB] TCS = 3900.00
[ScreenB] TCS = 3950.00
```

---

## 8. StockTicker explained step by step

1. **`event EventHandler<PriceChangedEventArgs>? PriceChanged`.** This is the subscription list. The `event` keyword restricts outsiders to `+=` and `-=`. They cannot raise it or overwrite the list, only the ticker can raise it.
2. **`UpdatePrice` decides whether anything happened.** It looks up the old price (0 for a new symbol), returns early if the price is unchanged, and otherwise stores the new price.
3. **It builds the event data.** `PriceChangedEventArgs` carries the symbol, old price, and new price, so observers can decide what matters to them.
4. **`OnPriceChanged` raises the event.** The `protected virtual On...` method is the standard .NET convention, so subclasses can hook in.
5. **Why `GetInvocationList()`?** A plain `PriceChanged?.Invoke(...)` calls handlers one by one. If one throws, the exception goes to the publisher and the remaining handlers never run. Looping over the invocation list with a `try/catch` per handler isolates failures.
6. **The ticker never mentions `MobileApp`, `EmailAlert`, or `PriceLogger`.** It only knows "someone may be listening." That is the whole point: adding an SMS alert later means writing one new class and one `+=`, with no change to `StockTicker`.

## 9. Events vs. textbook interfaces

| | C# events (`StockTicker`) | Textbook (`ClassicTicker`) |
| :--- | :--- | :--- |
| **Subscribe** | `ticker.PriceChanged += handler` | `ticker.Attach(observer)` |
| **Unsubscribe** | `-=` | `Detach` |
| **Observer shape** | Any method with the right signature | Must implement `IStockObserver` |
| **Subject list** | Managed by the compiler | You manage a `List<IStockObserver>` |
| **Best when** | Idiomatic .NET code | Observers need more than one method or shared behavior; explaining the GoF pattern |

Both are valid Observer. Say the pattern is the same (a subject notifies subscribers without knowing who they are), and C# events are the built-in language form of it.

---

## 10. Common pitfalls

- **Memory leak.** The publisher's event holds a reference to every subscribed handler. If a long-lived publisher outlives short-lived subscribers and they never unsubscribe (`-=`), those subscribers can never be garbage collected.
- **Lambdas are hard to unsubscribe.** `ticker.PriceChanged += (s, e) => ...` creates a new delegate you can't easily reference later. Keep the handler in a variable or use a named method if you need to unsubscribe.
- **Exceptions.** One throwing handler stops the rest unless you isolate them (Part 4).
- **Thread safety.** `PriceChanged?.Invoke(...)` is safe against a concurrent unsubscribe because the compiler reads the delegate once. Handlers still run on the *raising* thread, so UI observers may need to marshal to the UI thread.
- **`async void` handlers.** Events can't await handlers. An exception in an `async void` handler can crash the process because it can't be caught by the publisher.
- **Order.** Handlers run in subscription order, but you shouldn't rely on that.

---

## 11. Practice exercises

Try each one before looking anything up.

1. **Add a new observer.** Write `SmsAlert` that fires only when a symbol drops more than 3%. Subscribe it in `Program.cs`. Confirm you did not edit `StockTicker`.
2. **Per-symbol alerts.** Make `EmailAlert` take a symbol filter so it only reacts to `"INFY"`.
3. **Unsubscribe a lambda.** Subscribe a lambda, then try to remove it. Fix it by storing the lambda in a variable first.
4. **Demonstrate a leak.** Subscribe 1,000 short-lived objects to a long-lived ticker, drop your references, call `GC.Collect()`, and use a `WeakReference` to show they are still alive. Then unsubscribe and repeat.
5. **Test it.** Write an xUnit test that subscribes a fake observer, updates the price twice with the same value, and asserts the observer was called only once.
6. **Use the built-in interfaces.** Reimplement `ClassicTicker` with .NET's `IObservable<T>` and `IObserver<T>`, including an `IDisposable` unsubscribe token.
7. **Make it asynchronous.** Replace direct calls with a `Channel<PriceChangedEventArgs>` so the ticker doesn't wait for slow observers.

---

## 12. Interview questions to answer out loud

**Q: What problem does Observer solve?**
A: It lets a subject notify any number of dependents about changes without knowing who they are, so publisher and subscribers stay loosely coupled and subscribers can be added or removed at runtime.

**Q: How is Observer implemented in C#?**
A: With events and delegates (`event EventHandler<T>`), or with `IObservable<T>` / `IObserver<T>`.

**Q: What is the classic memory leak with events?**
A: A long-lived publisher holds references to subscribers through its event's delegate list. If subscribers don't unsubscribe, they can't be garbage collected.

**Q: What happens if one handler throws?**
A: With a plain multicast delegate the exception propagates to the publisher and the remaining handlers don't run. Loop over `GetInvocationList()` with a `try/catch` per handler to isolate them.

**Q: Observer vs. Pub/Sub?**
A: Observer is typically synchronous and in-process, with the subject calling observers directly. Pub/Sub decouples publisher and subscriber completely through a broker or event bus.

**Q: Observer vs. Mediator?**
A: Observer is one-to-many broadcast where the subject doesn't know its listeners. Mediator coordinates many-to-many interactions and holds the rules about who talks to whom.

**Q: Why the `event` keyword instead of a public delegate field?**
A: `event` prevents outsiders from raising the event or replacing the subscriber list. They can only subscribe and unsubscribe.

**Q: Which SOLID principles does Observer serve?**
A: Mainly OCP (add observers without editing the subject) and DIP (the subject depends on a delegate or interface, not concrete observers).

---

## 13. Quick checklist

- [ ] `BadStockTicker` hard-codes its subscribers, and I understand why that hurts
- [ ] `StockTicker` never references any concrete observer
- [ ] I can subscribe with `+=` and unsubscribe with `-=`
- [ ] An unchanged price notifies nobody
- [ ] One failing handler does not stop the others
- [ ] I can explain the event-based vs. interface-based forms
- [ ] I can explain the event memory leak and how to avoid it
- [ ] I can explain Observer vs. Pub/Sub and Observer vs. Mediator