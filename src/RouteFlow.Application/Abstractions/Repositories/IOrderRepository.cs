using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IOrderRepository
{
    Task AddAsync(
        Order order,
        CancellationToken ct = default);

    Task UpdateAsync(
        Order order,
        CancellationToken ct = default);

    Task<Order?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<IReadOnlyList<Order>> GetAllAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<Order>> GetPendingAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<Order>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct = default);
}