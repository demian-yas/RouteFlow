using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Vehicles.Update;

public class UpdateVehicleHandler
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;

    public UpdateVehicleHandler(IVehicleRepository vehicleRepository,
        IDeliveryRouteRepository deliveryRouteRepository)
    {
        _vehicleRepository = vehicleRepository;
        _deliveryRouteRepository = deliveryRouteRepository;
    }

    public async Task<VehicleDto> HandleAsync(UpdateVehicleCommand command, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Vehicle {command.Id} was not found.");

        ArgumentException.ThrowIfNullOrWhiteSpace(command.LicensePlate);
        if (await _vehicleRepository.ExistsByLicensePlateAsync(command.LicensePlate, vehicle.Id, ct))
            throw new BusinessConflictException("The license plate is already in use.");

        if (command.MaxWeight < vehicle.MaxWeight)
        {
            var routes = await _deliveryRouteRepository.GetByVehicleIdAsync(vehicle.Id, ct);
            if (routes.Any(route => (route.Status is DeliveryRouteStatus.Planned or DeliveryRouteStatus.InProgress) &&
                route.TotalWeight > command.MaxWeight))
            {
                throw new BusinessConflictException("The new capacity is below the weight of an active route.");
            }
        }

        vehicle.Update(command.Name, command.LicensePlate, command.MaxWeight);
        await _vehicleRepository.UpdateAsync(vehicle, ct);
        return VehicleDto.From(vehicle);
    }
}
