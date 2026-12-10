using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Vehicles.Activate;

public class ActivateVehicleHandler
{
    private readonly IVehicleRepository _vehicleRepository;

    public ActivateVehicleHandler(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task<VehicleDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Vehicle {id} was not found.");
        vehicle.Activate();
        await _vehicleRepository.UpdateAsync(vehicle, ct);
        return VehicleDto.From(vehicle);
    }
}
