using Microsoft.Extensions.DependencyInjection;
using RouteFlow.Application.Deliveries.Cancel;
using RouteFlow.Application.Deliveries.Complete;
using RouteFlow.Application.Deliveries.CompleteStop;
using RouteFlow.Application.Deliveries.GetAll;
using RouteFlow.Application.Deliveries.GetByDriverId;
using RouteFlow.Application.Deliveries.GetById;
using RouteFlow.Application.Deliveries.Start;
using RouteFlow.Application.Orders.Cancel;
using RouteFlow.Application.Orders.Create;
using RouteFlow.Application.Orders.GetAll;
using RouteFlow.Application.Orders.GetById;
using RouteFlow.Application.Orders.Update;
using RouteFlow.Application.Vehicles.Activate;
using RouteFlow.Application.Vehicles.Create;
using RouteFlow.Application.Vehicles.Deactivate;
using RouteFlow.Application.Vehicles.GetAll;
using RouteFlow.Application.Vehicles.GetById;
using RouteFlow.Application.Vehicles.Update;
using RouteFlow.Application.Warehouses.Create;
using RouteFlow.Application.Warehouses.Get;
using RouteFlow.Application.Warehouses.Update;

namespace RouteFlow.Application;

public static class Inject
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<Abstractions.Routing.AddressCoordinates>();
        services.AddScoped<GetOrderByIdHandler>();
        services.AddScoped<GetAllOrdersHandler>();
        services.AddScoped<UpdateOrderHandler>();
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<CancelOrderHandler>();

        services.AddScoped<GetVehicleByIdHandler>();
        services.AddScoped<GetAllVehiclesHandler>();
        services.AddScoped<UpdateVehicleHandler>();
        services.AddScoped<CreateVehicleHandler>();
        services.AddScoped<ActivateVehicleHandler>();
        services.AddScoped<DeactivateVehicleHandler>();

        services.AddScoped<GetWarehouseHandler>();
        services.AddScoped<UpdateWarehouseHandler>();
        services.AddScoped<CreateWarehouseHandler>();

        services.AddScoped<GetDeliveryRouteByIdHandler>();
        services.AddScoped<GetAllDeliveryRoutesHandler>();
        services.AddScoped<GetDeliveryRoutesByDriverIdHandler>();
        services.AddScoped<StartDeliveryRouteHandler>();
        services.AddScoped<CompleteDeliveryRouteHandler>();
        services.AddScoped<CancelDeliveryRouteHandler>();
        services.AddScoped<CompleteDeliveryStopHandler>();
        
        services.AddScoped<Optimization.Optimize.OptimizeHandler>();
        services.AddScoped<Optimization.Optimize.ApproveOptimizationHandler>();
        services.AddScoped<Users.ActiveDriversHandler>();
        return services;
    }
}
