using Microsoft.Extensions.DependencyInjection;

namespace RouteFlow.Infrastructure;

public static class Inject
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ApplicationDbContext>();
        
        return services;
    }
}