
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Commands.Orders;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;
using BookShop.Orders.Application.Queries.Orders;
using BookShop.Orders.Domain.Exceptions;
using BookShop.Orders.Presentation.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookShop.Orders.Presentation.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly ICommandHandler<CreateOrderCommand, OrderSummary>
        _createOrderHandler;

    private readonly ICommandHandler<UpdateOrderCommand, OrderSummary>
        _updateOrderHandler;

    private readonly ICommandHandler<DeleteOrderCommand, bool>
        _deleteOrderHandler;

    private readonly IQueryHandler<GetOrderByIdQuery, OrderSummary?>
        _getOrderByIdHandler;

    private readonly IQueryHandler<
        GetAllOrdersQuery,
        IReadOnlyList<OrderSummary>> _getAllOrdersHandler;

    private readonly IOrderService _orderService;

    public OrdersController(
        ICommandHandler<CreateOrderCommand, OrderSummary> createOrderHandler,
        ICommandHandler<UpdateOrderCommand, OrderSummary> updateOrderHandler,
        ICommandHandler<DeleteOrderCommand, bool> deleteOrderHandler,
        IQueryHandler<GetOrderByIdQuery, OrderSummary?> getOrderByIdHandler,
        IQueryHandler<GetAllOrdersQuery, IReadOnlyList<OrderSummary>>
            getAllOrdersHandler,
        IOrderService orderService)
    {
        _createOrderHandler = createOrderHandler;
        _updateOrderHandler = updateOrderHandler;
        _deleteOrderHandler = deleteOrderHandler;
        _getOrderByIdHandler = getOrderByIdHandler;
        _getAllOrdersHandler = getAllOrdersHandler;
        _orderService = orderService;
    }

    // POST /api/orders
    [HttpPost]
    public async Task<ActionResult<OrderSummary>> PlaceOrder(
        PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreateOrderCommand(
                request.CustomerId,
                request.Items.Select(item =>
                    new OrderItemInput(
                        item.ProductId,
                        item.Quantity,
                        item.UnitPrice)).ToList());

            var result = await _createOrderHandler.HandleAsync(
                command,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetOrder),
                new { id = result.Id },
                result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                Code = "INVALID_ORDER",
                exception.Message
            });
        }
    }

    // GET /api/orders
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderSummary>>> GetAllOrders(
        CancellationToken cancellationToken)
    {
        var result = await _getAllOrdersHandler.HandleAsync(
            new GetAllOrdersQuery(),
            cancellationToken);

        return Ok(result);
    }

    // GET /api/orders/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderSummary>> GetOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _getOrderByIdHandler.HandleAsync(
            new GetOrderByIdQuery(id),
            cancellationToken);

        if (result is null)
        {
            return NotFound(new
            {
                Code = "ORDER_NOT_FOUND",
                Message = "Order was not found."
            });
        }

        return Ok(result);
    }

    // PUT /api/orders/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<OrderSummary>> UpdateOrder(
        Guid id,
        PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new UpdateOrderCommand(
                id,
                request.Items.Select(item =>
                    new OrderItemInput(
                        item.ProductId,
                        item.Quantity,
                        item.UnitPrice)).ToList());

            var result = await _updateOrderHandler.HandleAsync(
                command,
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                Code = "ORDER_NOT_FOUND",
                exception.Message
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                Code = "INVALID_ORDER",
                exception.Message
            });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                Code = "ORDER_CANNOT_BE_UPDATED",
                exception.Message
            });
        }
    }

    // DELETE /api/orders/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await _deleteOrderHandler.HandleAsync(
            new DeleteOrderCommand(id),
            cancellationToken);

        if (!deleted)
        {
            return NotFound(new
            {
                Code = "ORDER_NOT_FOUND",
                Message = "Order was not found."
            });
        }

        return NoContent();
    }

    // POST /api/orders/{id}/cancel
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelOrder(Guid id)
    {
        try
        {
            await _orderService.CancelOrderAsync(id);

            return Ok(new
            {
                Message = "Order was cancelled."
            });
        }
        catch (DomainException exception)
        {
            return UnprocessableEntity(new
            {
                exception.Code,
                exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                Code = "ORDER_NOT_FOUND",
                exception.Message
            });
        }
    }

    // POST /api/orders/{id}/confirm
    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<OrderSummary>> ConfirmOrder(Guid id)
    {
        try
        {
            var result = await _orderService.ConfirmOrderAsync(id);

            return Ok(result);
        }
        catch (DomainException exception)
        {
            return UnprocessableEntity(new
            {
                exception.Code,
                exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                Code = "ORDER_NOT_FOUND",
                exception.Message
            });
        }
    }
}
