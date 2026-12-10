using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IOrderRepository
{
    public Task AddAsync(Order order, CancellationToken ct = default);
    public Task<Order?> GetByIdAsync(int id, CancellationToken ct = default);
    public Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken ct = default);
    public Task<IReadOnlyList<Order>> GetPendingAsync(CancellationToken ct = default);
    public Task<IReadOnlyList<Order>> GetByIdAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}