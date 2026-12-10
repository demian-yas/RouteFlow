using RouteFlow.Domain;
using Microsoft.EntityFrameworkCore;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Infrastructure.Repositories;

public class WarehouseRepository : IWarehouseRepository
{
    private readonly ApplicationDbContext _dbContext;

    public WarehouseRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(
        Warehouse warehouse,
        CancellationToken ct = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, ct);

        // Serialize warehouse creation so concurrent callers cannot both insert.
        await _dbContext.Database.ExecuteSqlRawAsync(
            "LOCK TABLE warehouses IN SHARE ROW EXCLUSIVE MODE", ct);

        if (await _dbContext.Warehouses.AnyAsync(ct))
            throw new BusinessConflictException("A warehouse already exists.");

        await _dbContext.Warehouses.AddAsync(warehouse, ct);
        await _dbContext.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateAsync(
        Warehouse warehouse,
        CancellationToken ct = default)
    {
        _dbContext.Warehouses.Update(warehouse);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<Warehouse?> GetAsync(
        CancellationToken ct = default)
    {
        return await _dbContext.Warehouses
            .SingleOrDefaultAsync(ct);
    }
}
