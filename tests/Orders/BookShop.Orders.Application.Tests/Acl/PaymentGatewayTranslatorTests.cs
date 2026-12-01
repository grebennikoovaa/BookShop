
using BookShop.Orders.Domain.Exceptions;
using BookShop.Orders.Infrastructure.Acl;
using Xunit;

namespace BookShop.Orders.Application.Tests.Acl;

public class PaymentGatewayTranslatorTests
{
    private readonly PaymentGatewayTranslator _translator = new();

    [Fact]
    public void Translate_ApprovedResponse_ReturnsApprovedResult()
    {
        var response = new ExternalPaymentResponse
        {
            TransactionId = "tx-123",
            AmountMinor = 2599,
            CurrencyCode = "USD",
            Status = "APPROVED"
        };

        var result = _translator.Translate(response);

        Assert.True(result.IsApproved);
        Assert.Equal("tx-123", result.ProviderReference);
    }

    [Fact]
    public void Translate_DeclinedResponse_ReturnsDeclinedResult()
    {
        var response = new ExternalPaymentResponse
        {
            TransactionId = "tx-456",
            AmountMinor = 1500,
            CurrencyCode = "EUR",
            Status = "DECLINED"
        };

        var result = _translator.Translate(response);

        Assert.False(result.IsApproved);
        Assert.Equal("tx-456", result.ProviderReference);
    }

    [Fact]
    public void Translate_AmountMinor_ConvertsToMoney()
    {
        var response = new ExternalPaymentResponse
        {
            TransactionId = "tx-789",
            AmountMinor = 2599,
            CurrencyCode = "USD",
            Status = "APPROVED"
        };

        var result = _translator.Translate(response);

        Assert.Equal(25.99m, result.Amount.Amount);
        Assert.Equal("USD", result.Amount.Currency);
    }

    [Fact]
    public void Translate_Timeout_ThrowsGatewayUnavailableException()
    {
        var response = new ExternalPaymentResponse
        {
            ErrorCode = "TIMEOUT",
            AmountMinor = 1000,
            CurrencyCode = "USD",
            Status = "DECLINED"
        };

        Assert.Throws<PaymentGatewayUnavailableException>(
            () => _translator.Translate(response));
    }

    [Fact]
    public void Translate_UnknownStatus_ThrowsArgumentException()
    {
        var response = new ExternalPaymentResponse
        {
            TransactionId = "tx-999",
            AmountMinor = 1000,
            CurrencyCode = "USD",
            Status = "UNKNOWN"
        };

        Assert.Throws<ArgumentException>(
            () => _translator.Translate(response));
    }
}
