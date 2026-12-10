using RouteFlow.Domain.Vehicle;

namespace RouteFlow.Application.Abstractions.Repositories;

public interface IVehicleRepository
{
    public Task AddAsync(
        Vehicle vehicle,
        CancellationToken ct = default);

    public Task<Vehicle?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    public Task<IReadOnlyList<Vehicle>> GetAllAsync(
        CancellationToken ct = default);

    public Task<IReadOnlyList<Vehicle>> GetActiveAsync(
        CancellationToken ct = default);

    public Task<IReadOnlyList<Vehicle>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct = default);

    public Task<bool> ExistsByLicensePlateAsync(
        string licensePlate,
        int? excludeVehicleId = null,
        CancellationToken ct = default);
}