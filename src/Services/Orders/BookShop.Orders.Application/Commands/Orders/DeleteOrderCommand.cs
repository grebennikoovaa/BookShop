
using BookShop.Orders.Application.Abstractions.Messaging;

namespace BookShop.Orders.Application.Commands.Orders;

public sealed record DeleteOrderCommand(Guid OrderId)
    : ICommand<bool>;
