using BookShop.Orders.Application.Ports;
using BookShop.Orders.Domain.Exceptions;
using BookShop.Orders.Domain.ValueObjects;

namespace BookShop.Orders.Infrastructure.Acl;

internal sealed class PaymentGatewayTranslator
{
    public PaymentGatewayResult Translate(ExternalPaymentResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (string.Equals(
                response.ErrorCode,
                "TIMEOUT",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new PaymentGatewayUnavailableException();
        }

        if (string.IsNullOrWhiteSpace(response.CurrencyCode))
        {
            throw new ArgumentException("Gateway response has no currency code.");
        }

        var amount = new Money(
            response.AmountMinor / 100m,
            response.CurrencyCode);

        var isApproved = response.Status?.ToUpperInvariant() switch
        {
            "APPROVED" => true,
            "DECLINED" => false,
            _ => throw new ArgumentException(
                $"Unknown payment status: {response.Status}")
        };

        return new PaymentGatewayResult(
            isApproved,
            response.TransactionId,
            amount,
            response.ErrorCode);
    }
}