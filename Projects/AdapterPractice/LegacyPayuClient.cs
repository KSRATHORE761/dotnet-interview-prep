// Legacy vendor: amounts in PAISE (int), returns a status code, id comes back via 'out'
public class LegacyPayuClient
{
    public int MakeTransaction(string card, int amountInPaise, string currency, out string txnRef)
    {
        txnRef  = $"PAYU - {amountInPaise}";
        return amountInPaise > 0 ? 0 :99;  // 0 = OK, anything else = error code
    }
}