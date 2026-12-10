using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Vehicles.GetAll;

public class GetAllVehiclesHandler
{
    private readonly IVehicleRepository _vehicleRepository;

    public GetAllVehiclesHandler(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task<IReadOnlyList<VehicleDto>> HandleAsync(CancellationToken ct = default)
    {
        var entities = await _vehicleRepository.GetAllAsync(ct);
        return entities.Select(VehicleDto.From).ToArray();
    }
}
