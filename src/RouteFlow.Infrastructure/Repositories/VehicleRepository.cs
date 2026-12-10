using RouteFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Vehicle;

namespace RouteFlow.Infrastructure.Repositories;

public class VehicleRepository : IVehicleRepository
{
    private readonly ApplicationDbContext _dbContext;
    
    public VehicleRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task AddAsync(
        Vehicle vehicle,
        CancellationToken ct = default)
    {
        await _dbContext.Vehicles.AddAsync(vehicle, ct);
        await SaveVehicleAsync(ct);
    }

    public async Task UpdateAsync(
        Vehicle vehicle,
        CancellationToken ct = default)
    {
        _dbContext.Vehicles.Update(vehicle);
        await SaveVehicleAsync(ct);
    }

    private async Task SaveVehicleAsync(CancellationToken ct)
    {
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_vehicles_LicensePlate"
        })
        {
            throw new BusinessConflictException("The license plate is already in use.", exception);
        }
    }

    public async Task<Vehicle?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return await _dbContext.Vehicles
            .FirstOrDefaultAsync(v => v.Id == id, ct);
    }

    public async Task<IReadOnlyList<Vehicle>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.Vehicles
            .OrderBy(v => v.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Vehicle>> GetActiveAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.Vehicles
            .Where(v => v.IsActive)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Vehicle>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct = default)
    {
        return await _dbContext.Vehicles
            .Where(v => ids.Contains(v.Id))
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsByLicensePlateAsync(
        string licensePlate,
        int? excludeVehicleId = null,
        CancellationToken ct = default)
    {
        var normalizedPlate = licensePlate
            .Trim()
            .ToUpperInvariant();

        var query = _dbContext.Vehicles
            .Where(v => v.LicensePlate == normalizedPlate);

        if (excludeVehicleId.HasValue)
        {
            query = query.Where(
                v => v.Id != excludeVehicleId.Value);
        }

        return await query.AnyAsync(ct);
    }
}
