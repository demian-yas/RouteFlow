using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Application.Warehouses.Create;

public class CreateWarehouseHandler
{
    private readonly IWarehouseRepository _warehouseRepository;

    public CreateWarehouseHandler(IWarehouseRepository warehouseRepository)
    {
        _warehouseRepository = warehouseRepository;
    }

    public async Task<WarehouseDto> HandleAsync(CreateWarehouseCommand command, CancellationToken ct = default)
    {
        if (await _warehouseRepository.GetAsync(ct) is not null)
            throw new BusinessConflictException("A warehouse already exists.");

        var warehouse = Warehouse.Create(command.Name, command.Address, command.Latitude, command.Longitude);
        await _warehouseRepository.AddAsync(warehouse, ct);
        return WarehouseDto.From(warehouse);
    }
}
