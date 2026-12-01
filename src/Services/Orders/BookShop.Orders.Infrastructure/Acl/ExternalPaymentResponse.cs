using System.Text.Json.Serialization;

namespace BookShop.Orders.Infrastructure.Acl;

internal sealed record ExternalPaymentResponse
{
    [JsonPropertyName("transaction_id")]
    public string? TransactionId { get; init; }

    [JsonPropertyName("amount_minor")]
    public long AmountMinor { get; init; }

    [JsonPropertyName("currency_code")]
    public string? CurrencyCode { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("error_code")]
    public string? ErrorCode { get; init; }
}