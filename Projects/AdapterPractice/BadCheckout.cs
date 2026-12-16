public class BadCheckout(LegacyPayuClient payu, FastPaySdk fastPay)
{
    public void Pay(string vendor, decimal rupees, string token)
    {
        if(vendor == "payu")
        {
            var code = payu.MakeTransaction(token,(int)(rupees * 100), "INR", out var txn);
            Console.WriteLine(code == 0 ? $"OK {txn}" : $"Failed {code}");
        }
        else if (vendor == "fastpay")
        {
            var response = fastPay.CreateCharge(new FastPayRequest
            {
                Token = token,
                AmountMinor = (long)(rupees * 100),
                Currency = "INR"
            });
            Console.WriteLine(response.Status == "succeeded" ? $"OK {response.Id}" : $"Failed {response.Error}");
        }

        // Vendor units, status codes, and types leak into business code.
        // A third vendor means another branch here AND in every other place that pays.
    }
}