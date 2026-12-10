namespace RouteFlow.Application.Vehicles.Update;

public record UpdateVehicleCommand(
    int Id,
    string Name,
    string LicensePlate,
    decimal MaxWeight);
