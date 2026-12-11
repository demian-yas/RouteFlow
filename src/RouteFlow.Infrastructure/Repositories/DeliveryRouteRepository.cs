using Microsoft.EntityFrameworkCore;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Delivery;

namespace RouteFlow.Infrastructure.Repositories;

public class DeliveryRouteRepository : IDeliveryRouteRepository
{
    private readonly ApplicationDbContext _dbContext;

    public DeliveryRouteRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int[]> WithSerializableApprovalAsync(Func<Task<int[]>> approve, CancellationToken ct)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var ids = await approve();
        await tx.CommitAsync(ct);
        return ids;
    }

    public Task<bool> HasActiveAssignmentAsync(int[] vehicles, Guid[] drivers, CancellationToken ct) =>
        _dbContext.DeliveryRoutes.AnyAsync(r =>
            (r.Status == DeliveryRouteStatus.Planned || r.Status == DeliveryRouteStatus.InProgress) &&
            (vehicles.Contains(r.VehicleId) || drivers.Contains(r.DriverId)), ct);

    public async Task AddAsync(
        DeliveryRoute route,
        CancellationToken ct = default)
    {
        await _dbContext.DeliveryRoutes.AddAsync(route, ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(
        DeliveryRoute route,
        CancellationToken ct = default)
    {
        if (_dbContext.Entry(route).State == EntityState.Detached)
            _dbContext.DeliveryRoutes.Update(route);
        
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task AddRangeAsync(
        IReadOnlyCollection<DeliveryRoute> routes,
        CancellationToken ct = default)
    {
        await _dbContext.DeliveryRoutes.AddRangeAsync(routes, ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<DeliveryRoute?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return await _dbContext.DeliveryRoutes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<IReadOnlyList<DeliveryRoute>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.DeliveryRoutes
            .Include(r => r.Stops)
            .OrderByDescending(r => r.DepartureTime)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeliveryRoute>> GetByDriverIdAsync(
        Guid driverId,
        CancellationToken ct = default)
    {
        return await _dbContext.DeliveryRoutes
            .Include(r => r.Stops)
            .Where(r => r.DriverId == driverId)
            .OrderByDescending(r => r.DepartureTime)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeliveryRoute>> GetByVehicleIdAsync(
        int vehicleId,
        CancellationToken ct = default)
    {
        return await _dbContext.DeliveryRoutes
            .Include(r => r.Stops)
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.DepartureTime)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DeliveryRoute>> GetActiveAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.DeliveryRoutes
            .Include(r => r.Stops)
            .Where(r =>
                r.Status == DeliveryRouteStatus.Planned ||
                r.Status == DeliveryRouteStatus.InProgress)
            .ToListAsync(ct);
    }
}
