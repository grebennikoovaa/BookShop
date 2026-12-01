
using BookShop.Orders.Application.Contracts;
using BookShop.Orders.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace BookShop.Orders.Infrastructure.Persistence.Repositories;

internal sealed class SqlOrderRepository : IOrderRepository
{
    private readonly OrderDbContext _dbContext;

    public SqlOrderRepository(OrderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Order order)
    {
        await _dbContext.Orders.AddAsync(order);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        return await _dbContext.Orders
            .Include(order => order.OrderLines)
            .FirstOrDefaultAsync(order => order.Id == id);
    }

    public async Task<Order?> GetForReadAsync(Guid id)
{
    return await _dbContext.Orders
        .AsNoTracking()
        .Include(order => order.OrderLines)
        .FirstOrDefaultAsync(order => order.Id == id);
}

public async Task<IReadOnlyList<Order>> GetAllForReadAsync()
{
    return await _dbContext.Orders
        .AsNoTracking()
        .Include(order => order.OrderLines)
        .ToListAsync();
}

    public async Task SaveAsync(Order order)
    {
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Order order)
    {
        _dbContext.Orders.Remove(order);
        await _dbContext.SaveChangesAsync();
    }
}
