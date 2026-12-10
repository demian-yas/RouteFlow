using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RouteFlow.Domain.Delivery;
using RouteFlow.Domain.Order;
using RouteFlow.Domain.Vehicle;
using RouteFlow.Domain.Warehouse;
using RouteFlow.Application.Abstractions;

namespace RouteFlow.Infrastructure;

public class ApplicationDbContext(IConfiguration configuration) : DbContext
{
    public DbSet<DeliveryRoute> DeliveryRoutes => Set<DeliveryRoute>();
    public DbSet<DeliveryStop> DeliveryStops => Set<DeliveryStop>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql(configuration.GetConnectionString("RouteFlow"));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}