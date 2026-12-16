// =====================================================
// PART 1: BAD CODE (business code calls vendors directly)
// =====================================================
Console.WriteLine("=== 1. BAD: vendor details everywhere ===");
var bad = new BadCheckout(new LegacyPayuClient(), new FastPaySdk());
bad.Pay("payu", 499.50m, "tok_1");
bad.Pay("fastpay", 250m, "tok_2");
bad.Pay("fastpay", 0m, "tok_3");

// =====================================================
// PART 2: ADAPTER (one vendor behind your interface)
// =====================================================
Console.WriteLine("\n=== 2. Adapter: PayU behind IPaymentGateway ===");
IPaymentGateway payuGateway = new PayuAdapter(new LegacyPayuClient());
var checkout = new CheckoutService(payuGateway);
checkout.Pay(499.50m, "tok_1");

// =====================================================
// PART 3: SWAP VENDORS (CheckoutService is never edited)
// =====================================================
Console.WriteLine("\n=== 3. Swap vendors ===");
IPaymentGateway[] gateways =
[
    new PayuAdapter(new LegacyPayuClient()),
    new FastPayAdapter(new FastPaySdk())
];

foreach (var gateway in gateways)
{
    var service = new CheckoutService(gateway);
    service.Pay(250m, "tok_2");
    service.Pay(0m, "tok_3");
}

