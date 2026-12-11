using System.ComponentModel.DataAnnotations;

namespace RouteFlow.Application.Warehouses.Update;

public record UpdateWarehouseCommand(
    [StringLength(200)] string Name,
    [StringLength(500)] string Address,
    double? Latitude,
    double? Longitude);
