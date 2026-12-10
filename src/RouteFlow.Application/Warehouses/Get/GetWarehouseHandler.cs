using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Warehouses.Get;

public class GetWarehouseHandler
{
    private readonly IWarehouseRepository _warehouseRepository;

    public GetWarehouseHandler(IWarehouseRepository warehouseRepository)
    {
        _warehouseRepository = warehouseRepository;
    }

    public async Task<WarehouseDto> HandleAsync(CancellationToken ct = default)
    {
        var warehouse = await _warehouseRepository.GetAsync(ct)
            ?? throw new KeyNotFoundException("The warehouse was not found.");
        return WarehouseDto.From(warehouse);
    }
}
