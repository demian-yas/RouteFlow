using Microsoft.Extensions.DependencyInjection;
using RouteFlow.Application.Orders.Create;

namespace RouteFlow.Application;

public static class Inject
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateOrderHandler>();
        
        return services;
    }
}