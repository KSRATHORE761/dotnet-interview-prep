// =====================================================
// PART 1: BAD CODE (publisher hard-codes its subscribers)
// =====================================================

Console.WriteLine("=== 1. BAD: hard-coded notifications ===");
var bad = new BadStockTicker();
bad.UpdatePrice("INFY",1500m);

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