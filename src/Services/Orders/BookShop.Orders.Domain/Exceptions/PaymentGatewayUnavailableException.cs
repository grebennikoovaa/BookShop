namespace BookShop.Orders.Domain.Exceptions;

public sealed class PaymentGatewayUnavailableException : DomainException
{
    public PaymentGatewayUnavailableException(
        string message = "Payment gateway is unavailable.")
        : base("PAYMENT_GATEWAY_UNAVAILABLE", message)
    {
    }
}