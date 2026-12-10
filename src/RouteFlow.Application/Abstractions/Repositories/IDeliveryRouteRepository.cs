using RouteFlow.Domain.Delivery;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IDeliveryRouteRepository
{
    Task AddAsync(
        DeliveryRoute route,
        CancellationToken ct = default);

    Task UpdateAsync(
        DeliveryRoute route,
        CancellationToken ct = default);

    Task AddRangeAsync(
        IReadOnlyCollection<DeliveryRoute> routes,
        CancellationToken ct = default);

    Task<DeliveryRoute?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<IReadOnlyList<DeliveryRoute>> GetAllAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<DeliveryRoute>> GetByDriverIdAsync(
        Guid driverId,
        CancellationToken ct = default);

    Task<IReadOnlyList<DeliveryRoute>> GetByVehicleIdAsync(
        int vehicleId,
        CancellationToken ct = default);

    Task<IReadOnlyList<DeliveryRoute>> GetActiveAsync(
        CancellationToken ct = default);
}