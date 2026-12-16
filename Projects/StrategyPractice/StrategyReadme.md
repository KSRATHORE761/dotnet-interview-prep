# Strategy Pattern Practice (C# Console Project)

A small console project to practice the **Strategy pattern** by moving from an `if/else` payment chain to interchangeable strategy classes.

---

## 1. What you will learn

- Why an `if/else` chain violates the **Open/Closed Principle (OCP)**
- How to define a strategy interface and concrete strategies
- The two common forms of Strategy:
  - **Selected by key** (`GoodCheckout`): the context holds many strategies and picks one by key. Common with DI.
  - **Textbook** (`PaymentContext`): the context holds one strategy chosen by the caller, and it can be swapped at runtime.
- How to add a new behavior without editing existing code

---

## 2. Setup

```bash
dotnet new console -n PaymentStrategyPractice
cd PaymentStrategyPractice
```

Requires .NET 8 or later (the code uses primary constructors and collection expressions).

Run with:

```bash
dotnet run
```

---

## 3. Project structure

```
PaymentStrategyPractice/
├── Program.cs             // Runs all demos (top-level statements + Print helper)
├── BadCheckout.cs         // The problem: if/else chain
├── PaymentResult.cs       // Result record returned by every strategy
├── IPaymentStrategy.cs    // The strategy interface
├── CardPayment.cs         // Concrete strategy (2% fee)
├── PaypalPayment.cs       // Concrete strategy (3% fee)
├── UpiPayment.cs          // Concrete strategy (no fee)
├── NetBankingPayment.cs   // OPTIONAL: Open/Closed proof (1% fee)
├── GoodCheckout.cs        // Context A: selects a strategy by key
└── PaymentContext.cs      // Context B: textbook, holds one strategy
```

All files share the global namespace (no `namespace` declaration), so no `using` statements are needed between them. If you add a namespace to one file, add the same namespace to the others.

---

## 4. What we code (the pieces)

1. `BadCheckout`: the if/else version
2. `PaymentResult`: a small record for the output
3. `IPaymentStrategy`: the interface
4. Concrete strategies: `CardPayment`, `PaypalPayment`, `UpiPayment`
5. `GoodCheckout`: the context that picks a strategy by key
6. `NetBankingPayment`: the Open/Closed proof (optional)
7. `PaymentContext`: the textbook version, which holds one strategy
8. `Program.cs`: the code that runs everything

## 5. Proper order to code them

| Step | Code this | Why now |
| :--- | :--- | :--- |
| 1 | `BadCheckout` | Run it with `"crypto"`. Nothing happens and nothing tells you. That is the problem. |
| 2 | `PaymentResult` | The interface refers to it, so it must exist first. |
| 3 | `IPaymentStrategy` | Two members: `Method` (the key) and `Pay(amount)`. |
| 4 | `CardPayment`, `PaypalPayment`, `UpiPayment` | One at a time, each with a different fee so they behave differently. |
| 5 | `GoodCheckout` | Start with `FirstOrDefault`, then upgrade to a dictionary with duplicate detection. |
| 6 | `Program.cs` (Part 2) | Call with `"card"`, `"UPI"`, `"crypto"` and confirm the error is thrown. |
| 7 | `NetBankingPayment` (optional) | Add it and watch `GoodCheckout` stay unchanged. |
| 8 | `PaymentContext` | Write the textbook form, call `SetStrategy`, compare with `GoodCheckout`. |
| 9 | Exercises | DI, keyed DI, then tests. |

In `Program.cs`, top-level statements go at the top and type declarations below them.

---

## 6. The code

### BadCheckout.cs

```csharp
public class BadCheckout
{
    public void Pay(string method, decimal amount)
    {
        if (method == "card")        { Console.WriteLine($"Card: {amount}"); }
        else if (method == "paypal") { Console.WriteLine($"PayPal: {amount}"); }
        else if (method == "upi")    { Console.WriteLine($"UPI: {amount}"); }
        // Every new method means editing this class (violates Open/Closed)
    }
}
```

### PaymentResult.cs

```csharp
public record PaymentResult(string Method, decimal Amount, decimal Fee)
{
    public decimal Total => Amount + Fee;
}
```

> Keep this as a plain top-level `record`. Do not wrap it inside `public class PaymentResult { ... }`. That would make it a nested type (`PaymentResult.PaymentResult`) with the same name as its container, which does not compile and would break every file that refers to `PaymentResult`.

### IPaymentStrategy.cs

```csharp
public interface IPaymentStrategy
{
    string Method { get; }                 // Key used to select this strategy
    PaymentResult Pay(decimal amount);
}
```

### CardPayment.cs

```csharp
public class CardPayment : IPaymentStrategy
{
    public string Method => "card";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: amount * 0.02m);  // 2% fee
}
```

### PaypalPayment.cs

```csharp
public class PaypalPayment : IPaymentStrategy
{
    public string Method => "paypal";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: amount * 0.03m);  // 3% fee
}
```

### UpiPayment.cs

```csharp
public class UpiPayment : IPaymentStrategy
{
    public string Method => "upi";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: 0m);              // No fee
}
```

### NetBankingPayment.cs (optional)

```csharp
public class NetBankingPayment : IPaymentStrategy
{
    public string Method => "netbanking";
    public PaymentResult Pay(decimal amount) => new(Method, amount, Fee: amount * 0.01m);  // 1% fee
}
```

### GoodCheckout.cs

```csharp
public class GoodCheckout
{
    private readonly Dictionary<string, IPaymentStrategy> _strategies = new(StringComparer.OrdinalIgnoreCase);

    public GoodCheckout(IEnumerable<IPaymentStrategy> strategies)
    {
        foreach (var strategy in strategies)
        {
            // Fail fast if two strategies claim the same key
            if (!_strategies.TryAdd(strategy.Method, strategy))
                throw new InvalidOperationException($"Duplicate payment method: {strategy.Method}");
        }
    }

    public PaymentResult Pay(string method, decimal amount)
    {
        if (!_strategies.TryGetValue(method, out var strategy))
            throw new NotSupportedException($"Unsupported method: {method}");

        return strategy.Pay(amount);
    }
}
```

### PaymentContext.cs

```csharp
public class PaymentContext(IPaymentStrategy strategy)
{
    private IPaymentStrategy _strategy = strategy;

    public void SetStrategy(IPaymentStrategy strategy) => _strategy = strategy;

    public PaymentResult Execute(decimal amount) => _strategy.Pay(amount);
}
```

### Program.cs

```csharp
// =====================================================
// PART 1: BAD CODE (if/else chain)
// =====================================================
Console.WriteLine("=== 1. BAD: if/else ===");
var bad = new BadCheckout();
bad.Pay("card", 500m);
bad.Pay("upi", 250m);
bad.Pay("crypto", 100m);   // Silently does nothing: no error, no log

// =====================================================
// PART 2: GOOD CODE (Strategy, selected by key)
// =====================================================
Console.WriteLine("\n=== 2. GOOD: Strategy selected by key ===");
var checkout = new GoodCheckout([new CardPayment(), new PaypalPayment(), new UpiPayment()]);

Print(checkout.Pay("card", 500m));
Print(checkout.Pay("UPI", 250m));      // Case-insensitive

try { checkout.Pay("crypto", 100m); }
catch (NotSupportedException ex) { Console.WriteLine($"Error: {ex.Message}"); }

// =====================================================
// PART 3 (OPTIONAL): OPEN/CLOSED IN ACTION
// One new class + one list entry. GoodCheckout is NOT edited.
// =====================================================
Console.WriteLine("\n=== 3. Add NetBanking (no edits to GoodCheckout) ===");
var extended = new GoodCheckout(
[
    new CardPayment(), new PaypalPayment(), new UpiPayment(),
    new NetBankingPayment()   // <-- the only change
]);
Print(extended.Pay("netbanking", 1000m));

// =====================================================
// PART 4: TEXTBOOK STRATEGY (caller picks the strategy)
// =====================================================
Console.WriteLine("\n=== 4. Textbook: context holds one strategy ===");
var context = new PaymentContext(new CardPayment());
Print(context.Execute(800m));

context.SetStrategy(new UpiPayment());   // Swap at runtime
Print(context.Execute(800m));

// ---------- helper ----------
static void Print(PaymentResult r) =>
    Console.WriteLine($"{r.Method,-10} amount: {r.Amount,8:F2}  fee: {r.Fee,6:F2}  total: {r.Total,8:F2}");
```

If you skip `NetBankingPayment`, delete Part 3 from `Program.cs`.

---

## 7. Expected output

```
=== 1. BAD: if/else ===
Card: 500
UPI: 250

=== 2. GOOD: Strategy selected by key ===
card       amount:   500.00  fee:  10.00  total:   510.00
upi        amount:   250.00  fee:   0.00  total:   250.00
Error: Unsupported method: crypto

=== 3. Add NetBanking (no edits to GoodCheckout) ===
netbanking amount:  1000.00  fee:  10.00  total:  1010.00

=== 4. Textbook: context holds one strategy ===
card       amount:   800.00  fee:  16.00  total:   816.00
upi        amount:   800.00  fee:   0.00  total:   800.00
```

---

## 8. GoodCheckout explained step by step

`GoodCheckout` is a lookup table plus a hand-off.

1. **The dictionary field.** `_strategies` maps a key (`"card"`, `"upi"`) to its strategy object. `StringComparer.OrdinalIgnoreCase` makes `"UPI"`, `"upi"`, and `"Upi"` all match.
2. **The constructor receives all strategies.** `IEnumerable<IPaymentStrategy>` means "give me every payment strategy." You pass a list by hand now, and DI will inject them automatically later.
3. **It loops and registers each one.** `TryAdd` returns `false` if the key already exists, so two strategies with the same `Method` fail immediately with a clear error instead of one silently hiding the other.
4. **`Pay` looks up the strategy.** `TryGetValue` finds the strategy for the requested method. If there isn't one, it throws `NotSupportedException`. Compare this with `BadCheckout`, which silently did nothing.
5. **It delegates to the strategy.** `strategy.Pay(amount)` is where the real work happens. `GoodCheckout` doesn't know or care whether it's card, UPI, or anything else, which is why it never needs editing when you add a method.

## 9. PaymentContext explained step by step

`PaymentContext` holds exactly one strategy at a time and runs it. It never chooses; the caller chooses.

1. **The constructor takes one strategy.** `PaymentContext(IPaymentStrategy strategy)` is a primary constructor. The caller decides which strategy to use and hands it in.
2. **It stores it in a field.** `_strategy` is initialized from the constructor parameter. It is a normal field, not `readonly`, so it can change later.
3. **`SetStrategy` swaps it at runtime.** Calling `context.SetStrategy(new UpiPayment())` replaces the strategy without creating a new context.
4. **`Execute` delegates.** It calls `_strategy.Pay(amount)` and returns the result. There is no `if`, no `switch`, and no key.

## 10. The difference between the two

| | `GoodCheckout` | `PaymentContext` |
| :--- | :--- | :--- |
| **Holds** | All strategies | One strategy |
| **Who picks** | The context, by key | The caller |
| **Best when** | The choice comes from runtime data (user input, a request field) | The caller already knows which algorithm to use |
| **Common with** | DI and keyed lookup | Textbook GoF examples |

Both are valid Strategy. The pattern is the same (an interface plus interchangeable implementations). Only *who selects* the strategy differs.

---

## 11. Practice exercises

Try each one before looking anything up.

1. **Add a method.** Add `WalletPayment` that throws an exception for amounts over 10,000. Confirm you did not edit `GoodCheckout`.
2. **Wire it with DI.** Install `Microsoft.Extensions.DependencyInjection`, register the strategies with `AddTransient<IPaymentStrategy, ...>()`, register `GoodCheckout`, and resolve it. The container injects every strategy as `IEnumerable<IPaymentStrategy>`.
3. **Keyed DI (.NET 8).** Register with `AddKeyedTransient<IPaymentStrategy, UpiPayment>("upi")` and resolve with `GetRequiredKeyedService<IPaymentStrategy>(method)`.
4. **Test duplicate detection.** Write an xUnit test proving `GoodCheckout` throws when two strategies share the same `Method`.
5. **Test the fees.** Verify card is 2%, PayPal is 3%, and UPI is 0%.
6. **Best-of strategy.** Write a `BestOfPayment` that wraps several strategies and picks the one with the lowest fee.

---

## 12. Interview questions to answer out loud

**Q: What problem does Strategy solve?**
A: It replaces a growing `if/else` or `switch` on a type or flag with interchangeable classes behind one interface, so new behavior is added without editing existing code (OCP).

**Q: Strategy vs. State?**
A: The structure is almost identical. In Strategy, the client usually chooses the algorithm and strategies are independent. In State, the object transitions between states itself and the states know about each other.

**Q: Strategy vs. Factory?**
A: A factory decides *which object to create*. A strategy is *the behavior* you plug in. They are often used together: a factory (or DI) supplies the right strategy.

**Q: When would you not use Strategy?**
A: When there is only one implementation and no real variation yet (YAGNI). Introduce it when a second or third variation actually appears.

**Q: Why a dictionary instead of `FirstOrDefault`?**
A: O(1) lookup, and duplicate keys fail at startup instead of silently picking the first match.

**Q: Which SOLID principles does Strategy serve?**
A: Mainly OCP (add behavior without editing existing code) and DIP (the context depends on an interface, not concrete classes).

---

## 13. Quick checklist

- [ ] `BadCheckout` silently ignores `"crypto"`, and I understand why that is bad
- [ ] `PaymentResult` is a top-level record (not nested in a class)
- [ ] Every strategy implements `IPaymentStrategy`
- [ ] `GoodCheckout` throws on unsupported and duplicate methods
- [ ] I can add a new payment method without editing `GoodCheckout`
- [ ] I can explain `GoodCheckout` vs. `PaymentContext` in one sentence
- [ ] I can explain Strategy vs. State