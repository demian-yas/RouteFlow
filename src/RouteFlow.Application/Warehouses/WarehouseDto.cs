using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Application.Warehouses;

public record WarehouseDto(
    int Id,
    string Name,
    string Address,
    double Latitude,
    double Longitude,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    internal static WarehouseDto From(Warehouse warehouse) => new(
        warehouse.Id,
        warehouse.Name,
        warehouse.Address,
        warehouse.Latitude,
        warehouse.Longitude,
        warehouse.CreatedAt,
        warehouse.UpdatedAt);
}
