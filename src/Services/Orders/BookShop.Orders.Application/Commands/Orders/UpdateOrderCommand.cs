
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Commands.Orders;

public sealed record UpdateOrderCommand(
    Guid OrderId,
    IReadOnlyCollection<OrderItemInput> Items
) : ICommand<OrderSummary>;
