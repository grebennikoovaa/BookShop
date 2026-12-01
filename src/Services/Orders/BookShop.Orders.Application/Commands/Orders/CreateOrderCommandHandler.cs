
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;
using BookShop.Orders.Domain.Aggregates;

namespace BookShop.Orders.Application.Commands.Orders;

public sealed class CreateOrderCommandHandler
    : ICommandHandler<CreateOrderCommand, OrderSummary>
{
    private readonly IOrderRepository _orderRepository;

    public CreateOrderCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderSummary> HandleAsync(
        CreateOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var items = command.Items.Select(item =>
            (item.ProductId, item.Quantity, item.UnitPrice));

        var order = Order.PlaceOrder(
            command.CustomerId,
            items,
            DateTime.UtcNow);

        await _orderRepository.AddAsync(order);

        return new OrderSummary(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.TotalAmount,
            order.OrderLines.Count);
    }
}
