using System.ComponentModel.DataAnnotations;

namespace RouteFlow.Application.Warehouses.Create;

public record CreateWarehouseCommand(
    [StringLength(200)] string Name,
    [StringLength(500)] string Address,
    double? Latitude,
    double? Longitude);
