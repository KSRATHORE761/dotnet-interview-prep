public class CheckoutService(IPaymentGateway gateway)
{
    public void Pay(decimal amountInRupees, string cardToken)
    {
        var result = gateway.Charge(amountInRupees, cardToken);
        var txn = string.IsNullOrEmpty(result.TransactionId) ? "no txn" : result.TransactionId;
        Console.WriteLine($"[Checkout] {(result.Success ? "SUCCESS" : "FAILED")}: {result.Message} ({txn})");
    }
}