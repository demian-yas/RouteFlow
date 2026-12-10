using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Vehicles.Deactivate;

public class DeactivateVehicleHandler
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;

    public DeactivateVehicleHandler(IVehicleRepository vehicleRepository,
        IDeliveryRouteRepository deliveryRouteRepository)
    {
        _vehicleRepository = vehicleRepository;
        _deliveryRouteRepository = deliveryRouteRepository;
    }

    public async Task<VehicleDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Vehicle {id} was not found.");

        var routes = await _deliveryRouteRepository.GetByVehicleIdAsync(vehicle.Id, ct);
        if (routes.Any(route => route.Status is DeliveryRouteStatus.Planned or DeliveryRouteStatus.InProgress))
            throw new BusinessConflictException("The vehicle has an active route.");

        vehicle.Deactivate();
        await _vehicleRepository.UpdateAsync(vehicle, ct);
        return VehicleDto.From(vehicle);
    }
}
