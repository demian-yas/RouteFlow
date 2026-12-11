using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Abstractions.Routing;

namespace RouteFlow.Application.Warehouses.Update;

public class UpdateWarehouseHandler
{
    private readonly AddressCoordinates _coordinates;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;

    public UpdateWarehouseHandler(AddressCoordinates coordinates, IWarehouseRepository warehouseRepository,
        IDeliveryRouteRepository deliveryRouteRepository)
    {
        _coordinates = coordinates;
        _warehouseRepository = warehouseRepository;
        _deliveryRouteRepository = deliveryRouteRepository;
    }

    public async Task<WarehouseDto> HandleAsync(UpdateWarehouseCommand command, CancellationToken ct = default)
    {
        var warehouse = await _warehouseRepository.GetAsync(ct)
            ?? throw new KeyNotFoundException("The warehouse was not found.");

        var point = await _coordinates.ResolveAsync(command.Address, command.Latitude, command.Longitude,
            command.Address.Trim() == warehouse.Address ? new(warehouse.Latitude, warehouse.Longitude) : null, ct);
        if (warehouse.Latitude != point.Latitude || warehouse.Longitude != point.Longitude)
        {
            var activeRoutes = await _deliveryRouteRepository.GetActiveAsync(ct);
            if (activeRoutes.Count > 0)
                throw new BusinessConflictException("Warehouse coordinates cannot change while routes are active.");
        }

        warehouse.Update(command.Name, command.Address, point.Latitude, point.Longitude);
        await _warehouseRepository.UpdateAsync(warehouse, ct);
        return WarehouseDto.From(warehouse);
    }
}
