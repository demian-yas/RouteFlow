using RouteFlow.Domain.Vehicle;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IVehicleRepository
{
    Task AddAsync(
        Vehicle vehicle,
        CancellationToken ct = default);

    Task UpdateAsync(
        Vehicle vehicle,
        CancellationToken ct = default);

    Task<Vehicle?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<IReadOnlyList<Vehicle>> GetAllAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<Vehicle>> GetActiveAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<Vehicle>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct = default);

    Task<bool> ExistsByLicensePlateAsync(
        string licensePlate,
        int? excludeVehicleId = null,
        CancellationToken ct = default);
}