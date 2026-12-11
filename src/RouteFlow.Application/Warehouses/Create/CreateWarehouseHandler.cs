using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Application.Warehouses.Create;

public class CreateWarehouseHandler
{
    private readonly AddressCoordinates _coordinates;
    private readonly IWarehouseRepository _warehouseRepository;

    public CreateWarehouseHandler(AddressCoordinates coordinates, IWarehouseRepository warehouseRepository)
    {
        _coordinates = coordinates;
        _warehouseRepository = warehouseRepository;
    }

    public async Task<WarehouseDto> HandleAsync(CreateWarehouseCommand command, CancellationToken ct = default)
    {
        if (await _warehouseRepository.GetAsync(ct) is not null)
            throw new BusinessConflictException("A warehouse already exists.");

        var point = await _coordinates.ResolveAsync(command.Address, command.Latitude, command.Longitude,
            null, ct);
        var warehouse = Warehouse.Create(command.Name, command.Address, point.Latitude, point.Longitude);
        await _warehouseRepository.AddAsync(warehouse, ct);
        return WarehouseDto.From(warehouse);
    }
}
