public class PayuAdapter(LegacyPayuClient  client) : IPaymentGateway
{
    public PaymentResult Charge(decimal amountInRupees, string cardToken)
    {
        var paise = (int)Math.Round(amountInRupees * 100m);
        var code = client.MakeTransaction(cardToken, paise, "INR", out var txnRef);
        return code == 0                                                 // Translate result
            ? new PaymentResult(true, txnRef, "Approved by PayU")
            : new PaymentResult(false, "", $"PayU error code {code}");
    }
}