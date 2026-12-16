// Designed around YOUR needs: rupees as decimal, one result type, no vendor vocabulary
public interface IPaymentGateway
{
    PaymentResult Charge(decimal amountInRupees, string cardToken);
}