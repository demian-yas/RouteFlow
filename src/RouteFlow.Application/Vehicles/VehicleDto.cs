using RouteFlow.Domain.Vehicle;

namespace RouteFlow.Application.Vehicles;

public record VehicleDto(
    int Id,
    string Name,
    string LicensePlate,
    decimal MaxWeight,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    internal static VehicleDto From(Vehicle vehicle) => new(
        vehicle.Id,
        vehicle.Name,
        vehicle.LicensePlate,
        vehicle.MaxWeight,
        vehicle.IsActive,
        vehicle.CreatedAt,
        vehicle.UpdatedAt);
}
