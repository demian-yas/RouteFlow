namespace RouteFlow.Application.Vehicles.Create;

public record CreateVehicleCommand(
    string Name,
    string LicensePlate,
    decimal MaxWeight);
