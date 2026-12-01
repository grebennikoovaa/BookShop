
using BookShop.Orders.Domain.Aggregates;

namespace BookShop.Orders.Application.Contracts;

public interface IOrderRepository
{
    Task AddAsync(Order order);

    Task<Order?> GetByIdAsync(Guid id);

    Task<Order?> GetForReadAsync(Guid id);

    Task<IReadOnlyList<Order>> GetAllForReadAsync();

    Task SaveAsync(Order order);

    Task DeleteAsync(Order order);
}
