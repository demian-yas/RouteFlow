namespace RouteFlow.Application.Warehouses.Create;

public record CreateWarehouseCommand(
    string Name,
    string Address,
    double Latitude,
    double Longitude);
