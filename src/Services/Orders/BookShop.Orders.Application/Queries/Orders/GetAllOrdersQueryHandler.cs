
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Queries.Orders;

public sealed class GetAllOrdersQueryHandler
    : IQueryHandler<GetAllOrdersQuery, IReadOnlyList<OrderSummary>>
{
    private readonly IOrderRepository _orderRepository;

    public GetAllOrdersQueryHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<IReadOnlyList<OrderSummary>> HandleAsync(
        GetAllOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetAllForReadAsync();

        return orders.Select(order => new OrderSummary(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.TotalAmount,
            order.OrderLines.Count))
            .ToList();
    }
}
