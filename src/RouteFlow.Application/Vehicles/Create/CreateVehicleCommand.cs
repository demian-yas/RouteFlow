using System.ComponentModel.DataAnnotations;

namespace RouteFlow.Application.Vehicles.Create;

public record CreateVehicleCommand(
    [StringLength(200)] string Name,
    [StringLength(20)] string LicensePlate,
    decimal MaxWeight);
