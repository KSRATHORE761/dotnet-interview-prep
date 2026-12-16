using  StrategyPractice;
Console.WriteLine("=== 1. BAD: if/else ===");

var badCheckout  = new BadCheckout();
badCheckout.Pay("card",500m);
badCheckout.Pay("upi", 250m);
badCheckout.Pay("crypto", 100m);   // Silently does nothing: no error, no log

// =====================================================
// PART 2: GOOD CODE (Strategy, selected by key)
// =====================================================
Console.WriteLine("\n=== 2. GOOD: Strategy selected by key ===");
var checkout = new GoodCheckout([new CardPayment(), new PaypalPayment(), new UpiPayment()]);

Print(checkout.Pay("card", 500m));
Print(checkout.Pay("UPI", 250m));      // Case-insensitive

try { checkout.Pay("crypto", 100m); }
catch (NotSupportedException ex) { Console.WriteLine($"Error: {ex.Message}"); }

// ---------- helper ----------
static void Print(PaymentResult r) =>
    Console.WriteLine($"{r.Method,-10} amount: {r.Amount,8:F2}  fee: {r.Fee,6:F2}  total: {r.Total,8:F2}");

// =====================================================
// PART 3: TEXTBOOK STRATEGY (caller picks the strategy)
// The context holds ONE strategy and can swap it at runtime.
// =====================================================
Console.WriteLine("\n=== 4. Textbook: context holds one strategy ===");
var context = new PaymentContext(new CardPayment());
Print(context.Execute(800m));

context.SetStrategy(new UpiPayment());   // Swap at runtime
Print(context.Execute(800m));