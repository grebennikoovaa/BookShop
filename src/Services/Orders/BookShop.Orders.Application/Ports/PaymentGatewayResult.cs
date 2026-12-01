using BookShop.Orders.Domain.ValueObjects;

namespace BookShop.Orders.Application.Ports;

public sealed record PaymentGatewayResult(
    bool IsApproved,
    string? ProviderReference,
    Money Amount,
    string? ErrorCode);