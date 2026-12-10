namespace RouteFlow.Application.Warehouses.Update;

public record UpdateWarehouseCommand(
    string Name,
    string Address,
    double Latitude,
    double Longitude);
