using BookShop.Orders.Domain.ValueObjects;

namespace BookShop.Orders.Application.Ports;

public interface IPaymentGatewayPort
{
    Task<PaymentGatewayResult> AuthorizeAsync(
        PaymentId paymentId,
        Money amount,
        CancellationToken cancellationToken);
}