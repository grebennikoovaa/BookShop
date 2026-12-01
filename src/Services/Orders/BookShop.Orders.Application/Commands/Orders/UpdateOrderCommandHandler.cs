
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;

namespace BookShop.Orders.Application.Commands.Orders;

public sealed class UpdateOrderCommandHandler
    : ICommandHandler<UpdateOrderCommand, OrderSummary>
{
    private readonly IOrderRepository _orderRepository;

    public UpdateOrderCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderSummary> HandleAsync(
        UpdateOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(command.OrderId)
            ?? throw new KeyNotFoundException("Order not found.");

        var items = command.Items.Select(item =>
            (item.ProductId, item.Quantity, item.UnitPrice));

        order.UpdateOrderLines(items);

        await _orderRepository.SaveAsync(order);

        return new OrderSummary(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.TotalAmount,
            order.OrderLines.Count);
    }
}
