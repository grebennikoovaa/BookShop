using BookShop.Orders.Application.Ports;

namespace BookShop.Orders.Infrastructure.Acl;

internal sealed class PaymentGatewayFacade(
    PaymentGatewayAdapter adapter,
    PaymentGatewayTranslator translator) : IPaymentGatewayPort
{
    public async Task<PaymentGatewayResult> AuthorizeAsync(
        Domain.ValueObjects.PaymentId paymentId,
        Domain.ValueObjects.Money amount,
        CancellationToken cancellationToken)
    {
        var request = new ExternalPaymentRequest
        {
            PaymentId = paymentId.Value.ToString(),
            AmountMinor = checked((long)(amount.Amount * 100)),
            CurrencyCode = amount.Currency
        };

        var response = await adapter.AuthorizeAsync(
            request,
            cancellationToken);

        return translator.Translate(response);
    }
}