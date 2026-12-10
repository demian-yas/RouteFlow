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
        await _dbContext.Warehouses.AddAsync(warehouse, ct);
        await _dbContext.SaveChangesAsync(ct);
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