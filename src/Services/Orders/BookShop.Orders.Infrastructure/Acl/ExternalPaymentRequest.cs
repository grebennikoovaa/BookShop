using System.Text.Json.Serialization;

namespace BookShop.Orders.Infrastructure.Acl;

internal sealed record ExternalPaymentRequest
{
    [JsonPropertyName("payment_id")]
    public string PaymentId { get; init; } = string.Empty;

    [JsonPropertyName("amount_minor")]
    public long AmountMinor { get; init; }

    [JsonPropertyName("currency_code")]
    public string CurrencyCode { get; init; } = string.Empty;
}