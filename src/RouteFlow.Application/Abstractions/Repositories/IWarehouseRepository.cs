using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IWarehouseRepository
{
    public Task AddAsync(
        Warehouse warehouse,
        CancellationToken ct = default);

    public Task<Warehouse?> GetAsync(
        CancellationToken ct = default);
}