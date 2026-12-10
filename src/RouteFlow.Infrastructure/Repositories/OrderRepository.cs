using Microsoft.EntityFrameworkCore;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Order;

namespace RouteFlow.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _dbContext;
    
    public OrderRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task AddAsync(
        Order order,
        CancellationToken ct = default)
    {
        await _dbContext.Orders.AddAsync(order, ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(
        Order order,
        CancellationToken ct = default)
    {
        _dbContext.Orders.Update(order);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<Order?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return await _dbContext.Orders
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<IReadOnlyList<Order>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.Orders
            .OrderBy(o => o.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> GetPendingAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.Orders
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderBy(o => o.DeadlineTime)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct = default)
    {
        return await _dbContext.Orders
            .Where(o => ids.Contains(o.Id))
            .ToListAsync(ct);
    }
}