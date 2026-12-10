using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IWarehouseRepository
{
    Task AddAsync(
        Warehouse warehouse,
        CancellationToken ct = default);

    Task UpdateAsync(
        Warehouse warehouse,
        CancellationToken ct = default);

    Task<Warehouse?> GetAsync(
        CancellationToken ct = default);
}