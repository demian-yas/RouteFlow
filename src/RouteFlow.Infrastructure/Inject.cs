using Microsoft.Extensions.DependencyInjection;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RouteFlow.Application.Users;
using RouteFlow.Infrastructure.Identity;

namespace RouteFlow.Infrastructure;

public static class Inject
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("RouteFlow")));
        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
        }).AddEntityFrameworkStores<ApplicationDbContext>().AddSignInManager();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<AdminBootstrap>();

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IDeliveryRouteRepository, DeliveryRouteRepository>();
        
        return services;
    }
}