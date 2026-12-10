using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IDeliveryRouteRepository
{
    public Task AddAsync(
        DeliveryRoute route,
        CancellationToken ct = default);

    public Task AddRangeAsync(
        IReadOnlyCollection<DeliveryRoute> routes,
        CancellationToken ct = default);

    public Task<DeliveryRoute?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    public Task<IReadOnlyList<DeliveryRoute>> GetAllAsync(
        CancellationToken ct = default);

    public Task<IReadOnlyList<DeliveryRoute>> GetByDriverIdAsync(
        Guid driverId,
        CancellationToken ct = default);

    public Task<IReadOnlyList<DeliveryRoute>> GetByVehicleIdAsync(
        int vehicleId,
        CancellationToken ct = default);

    public Task<IReadOnlyList<DeliveryRoute>> GetActiveAsync(
        CancellationToken ct = default);
}