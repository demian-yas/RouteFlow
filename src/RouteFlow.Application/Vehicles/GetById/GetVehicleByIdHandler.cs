using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Vehicles.GetById;

public class GetVehicleByIdHandler
{
    private readonly IVehicleRepository _vehicleRepository;

    public GetVehicleByIdHandler(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task<VehicleDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Vehicle {id} was not found.");
        return VehicleDto.From(vehicle);
    }
}
