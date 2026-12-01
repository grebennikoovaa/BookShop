
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Commands.Orders;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    IReadOnlyCollection<OrderItemInput> Items
) : ICommand<OrderSummary>;

public sealed record OrderItemInput(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
