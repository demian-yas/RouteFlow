using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Warehouses.Update;

public class UpdateWarehouseHandler
{
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;

    public UpdateWarehouseHandler(IWarehouseRepository warehouseRepository,
        IDeliveryRouteRepository deliveryRouteRepository)
    {
        _warehouseRepository = warehouseRepository;
        _deliveryRouteRepository = deliveryRouteRepository;
    }

    public async Task<WarehouseDto> HandleAsync(UpdateWarehouseCommand command, CancellationToken ct = default)
    {
        var warehouse = await _warehouseRepository.GetAsync(ct)
            ?? throw new KeyNotFoundException("The warehouse was not found.");

        if (warehouse.Latitude != command.Latitude || warehouse.Longitude != command.Longitude)
        {
            var activeRoutes = await _deliveryRouteRepository.GetActiveAsync(ct);
            if (activeRoutes.Count > 0)
                throw new BusinessConflictException("Warehouse coordinates cannot change while routes are active.");
        }

        warehouse.Update(command.Name, command.Address, command.Latitude, command.Longitude);
        await _warehouseRepository.UpdateAsync(warehouse, ct);
        return WarehouseDto.From(warehouse);
    }
}
