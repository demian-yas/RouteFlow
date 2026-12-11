using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Vehicles;
using RouteFlow.Application.Vehicles.GetById;
using RouteFlow.Application.Vehicles.GetAll;
using RouteFlow.Application.Vehicles.Create;
using RouteFlow.Application.Vehicles.Update;
using RouteFlow.Application.Vehicles.Activate;
using RouteFlow.Application.Vehicles.Deactivate;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/vehicles")]
[Authorize(Roles = Access.Staff)]
public sealed class VehiclesController : ControllerBase
{
    private readonly GetVehicleByIdHandler _getVehicleById;
    private readonly GetAllVehiclesHandler _getAllVehicles;
    private readonly CreateVehicleHandler _createVehicle;
    private readonly UpdateVehicleHandler _updateVehicle;
    private readonly ActivateVehicleHandler _activateVehicle;
    private readonly DeactivateVehicleHandler _deactivateVehicle;

    public VehiclesController(
        GetVehicleByIdHandler getVehicleById,
        GetAllVehiclesHandler getAllVehicles,
        CreateVehicleHandler createVehicle,
        UpdateVehicleHandler updateVehicle,
        ActivateVehicleHandler activateVehicle,
        DeactivateVehicleHandler deactivateVehicle)
    {
        _getVehicleById = getVehicleById;
        _getAllVehicles = getAllVehicles;
        _createVehicle = createVehicle;
        _updateVehicle = updateVehicle;
        _activateVehicle = activateVehicle;
        _deactivateVehicle = deactivateVehicle;
    }

    [HttpGet("{id:int}")]
    public Task<VehicleDto> Get(int id, CancellationToken ct) =>
        _getVehicleById.HandleAsync(id, ct);

    [HttpGet]
    public Task<IReadOnlyList<VehicleDto>> List(CancellationToken ct) => _getAllVehicles.HandleAsync(ct);

    [HttpPost]
    [ProducesResponseType<VehicleDto>(201)]
    public async Task<ActionResult<VehicleDto>> Create(CreateVehicleCommand command, CancellationToken ct)
    {
        var result = await _createVehicle.HandleAsync(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [SerializableWrite, HttpPut("{id:int}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(int id, CreateVehicleCommand command, CancellationToken ct)
    {
        await _updateVehicle.HandleAsync(new UpdateVehicleCommand(id,
            command.Name, command.LicensePlate, command.MaxWeight), ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/activate")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Activate(int id, CancellationToken ct)
    {
        await _activateVehicle.HandleAsync(id, ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/deactivate")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        await _deactivateVehicle.HandleAsync(id, ct);
        return NoContent();
    }
}
