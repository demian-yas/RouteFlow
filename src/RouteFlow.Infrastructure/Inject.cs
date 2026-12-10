using Microsoft.Extensions.DependencyInjection;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Infrastructure.Repositories;

namespace RouteFlow.Infrastructure;

public static class Inject
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ApplicationDbContext>();

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IDeliveryRouteRepository, DeliveryRouteRepository>();
        
        return services;
    }
}