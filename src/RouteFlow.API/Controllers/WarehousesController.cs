using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Warehouses;
using RouteFlow.Application.Warehouses.Get;
using RouteFlow.Application.Warehouses.Create;
using RouteFlow.Application.Warehouses.Update;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/warehouses")]
[Authorize(Roles = Access.Staff)]
public sealed class WarehousesController : ControllerBase
{
    private readonly GetWarehouseHandler _getWarehouse;
    private readonly CreateWarehouseHandler _createWarehouse;
    private readonly UpdateWarehouseHandler _updateWarehouse;

    public WarehousesController(
        GetWarehouseHandler getWarehouse,
        CreateWarehouseHandler createWarehouse,
        UpdateWarehouseHandler updateWarehouse)
    {
        _getWarehouse = getWarehouse;
        _createWarehouse = createWarehouse;
        _updateWarehouse = updateWarehouse;
    }

    [HttpGet]
    public Task<WarehouseDto> Get(CancellationToken ct) =>
        _getWarehouse.HandleAsync(ct);

    [HttpPost]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType<WarehouseDto>(201)]
    public async Task<ActionResult<WarehouseDto>> Create(CreateWarehouseCommand command, CancellationToken ct)
    {
        var result = await _createWarehouse.HandleAsync(command, ct);
        return CreatedAtAction(nameof(Get), result);
    }

    [SerializableWrite, HttpPut]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(UpdateWarehouseCommand command, CancellationToken ct)
    {
        await _updateWarehouse.HandleAsync(command, ct);
        return NoContent();
    }
}
