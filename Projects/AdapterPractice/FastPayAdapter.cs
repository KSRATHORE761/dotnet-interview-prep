public class FastPayAdapter(FastPaySdk sdk) : IPaymentGateway
{
    public PaymentResult Charge(decimal amountInRupees, string cardToken)
    {
        var response = sdk.CreateCharge(new FastPayRequest
        {
            Token = cardToken,
            AmountMinor = (long)Math.Round(amountInRupees * 100m),
            Currency = "INR"
        });
         return response.Status == "succeeded"                             // Translate response
            ? new PaymentResult(true, response.Id, "Approved by FastPay")
            : new PaymentResult(false, "", response.Error ?? "Unknown error");
    }
}