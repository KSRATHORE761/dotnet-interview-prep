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

// ---------- helper ----------
static void Show(Order? order) =>
    Console.WriteLine(order is null
        ? "-> not found"
        : $"-> Order {order.Id}: {order.Customer}, {order.Total:F2}");
