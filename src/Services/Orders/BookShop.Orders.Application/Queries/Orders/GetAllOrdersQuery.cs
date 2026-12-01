
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Queries.Orders;

public sealed record GetAllOrdersQuery()
    : IQuery<IReadOnlyList<OrderSummary>>;
