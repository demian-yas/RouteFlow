using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Vehicle;

namespace RouteFlow.Application.Vehicles.Create;

public class CreateVehicleHandler
{
    private readonly IVehicleRepository _vehicleRepository;

    public CreateVehicleHandler(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task<VehicleDto> HandleAsync(CreateVehicleCommand command, CancellationToken ct = default)
    {
        var vehicle = Vehicle.Create(command.Name, command.LicensePlate, command.MaxWeight);
        if (await _vehicleRepository.ExistsByLicensePlateAsync(vehicle.LicensePlate, ct: ct))
            throw new BusinessConflictException("The license plate is already in use.");

        await _vehicleRepository.AddAsync(vehicle, ct);
        return VehicleDto.From(vehicle);
    }
}
