
using BookShop.Orders.Application.Abstractions.Messaging;
using BookShop.Orders.Application.Commands.Orders;
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Application.DTOs;
using BookShop.Orders.Application.Queries.Orders;
using BookShop.Orders.Application.Services;
using BookShop.Orders.Infrastructure;
using BookShop.Orders.Infrastructure.Persistence.Seeders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Application service
builder.Services.AddScoped<IOrderService>(serviceProvider =>
    new OrderService(
        serviceProvider.GetRequiredService<IOrderRepository>(),
        serviceProvider.GetRequiredService<IPaymentRepository>(),
        serviceProvider.GetRequiredService<
            BookShop.Orders.Application.Ports.IPaymentGatewayPort>(),
        builder.Configuration["PaymentGateway:Currency"] ?? "USD"));

// CQRS command handlers
builder.Services.AddScoped<
    ICommandHandler<CreateOrderCommand, OrderSummary>,
    CreateOrderCommandHandler>();

builder.Services.AddScoped<
    ICommandHandler<UpdateOrderCommand, OrderSummary>,
    UpdateOrderCommandHandler>();

builder.Services.AddScoped<
    ICommandHandler<DeleteOrderCommand, bool>,
    DeleteOrderCommandHandler>();

// CQRS query handlers
builder.Services.AddScoped<
    IQueryHandler<GetOrderByIdQuery, OrderSummary?>,
    GetOrderByIdQueryHandler>();

builder.Services.AddScoped<
    IQueryHandler<GetAllOrdersQuery, IReadOnlyList<OrderSummary>>,
    GetAllOrdersQueryHandler>();

// Infrastructure
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    await using var scope = app.Services.CreateAsyncScope();

    var seeder = scope.ServiceProvider
        .GetRequiredService<IOrderDataSeeder>();

    await seeder.SeedAsync();
}

app.MapControllers();

app.Run();
