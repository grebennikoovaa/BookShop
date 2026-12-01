
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Queries.Orders;

public sealed class GetOrderByIdQueryHandler
    : IQueryHandler<GetOrderByIdQuery, OrderSummary?>
{
    private readonly IOrderRepository _orderRepository;

    public GetOrderByIdQueryHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderSummary?> HandleAsync(
        GetOrderByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetForReadAsync(query.OrderId);

        if (order is null)
            return null;

        return new OrderSummary(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.TotalAmount,
            order.OrderLines.Count);
    }
}
