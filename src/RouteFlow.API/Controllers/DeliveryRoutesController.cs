using RouteFlow.Application.Abstractions.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Deliveries;
using RouteFlow.Application.Deliveries.GetById;
using RouteFlow.Application.Deliveries.GetAll;
using RouteFlow.Application.Deliveries.GetByDriverId;
using RouteFlow.Application.Deliveries.Start;
using RouteFlow.Application.Deliveries.Complete;
using RouteFlow.Application.Deliveries.CompleteStop;
using RouteFlow.Application.Deliveries.Cancel;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/delivery-routes")]
[Authorize]
public sealed class DeliveryRoutesController : ControllerBase
{
    private readonly GetDeliveryRouteByIdHandler _getDeliveryRouteById;
    private readonly GetAllDeliveryRoutesHandler _getAllDeliveryRoutes;
    private readonly GetDeliveryRoutesByDriverIdHandler _getDeliveryRoutesByDriverId;
    private readonly StartDeliveryRouteHandler _startDeliveryRoute;
    private readonly CompleteDeliveryRouteHandler _completeDeliveryRoute;
    private readonly CompleteDeliveryStopHandler _completeDeliveryStop;
    private readonly CancelDeliveryRouteHandler _cancelDeliveryRoute;

    public DeliveryRoutesController(
        GetDeliveryRouteByIdHandler getDeliveryRouteById,
        GetAllDeliveryRoutesHandler getAllDeliveryRoutes,
        GetDeliveryRoutesByDriverIdHandler getDeliveryRoutesByDriverId,
        StartDeliveryRouteHandler startDeliveryRoute,
        CompleteDeliveryRouteHandler completeDeliveryRoute,
        CompleteDeliveryStopHandler completeDeliveryStop,
        CancelDeliveryRouteHandler cancelDeliveryRoute)
    {
        _getDeliveryRouteById = getDeliveryRouteById;
        _getAllDeliveryRoutes = getAllDeliveryRoutes;
        _getDeliveryRoutesByDriverId = getDeliveryRoutesByDriverId;
        _startDeliveryRoute = startDeliveryRoute;
        _completeDeliveryRoute = completeDeliveryRoute;
        _completeDeliveryStop = completeDeliveryStop;
        _cancelDeliveryRoute = cancelDeliveryRoute;
    }

    [HttpGet]
    [Authorize(Roles = Access.Staff)]
    public Task<IReadOnlyList<DeliveryRouteDto>> List(CancellationToken ct) => _getAllDeliveryRoutes.HandleAsync(ct);

    [HttpGet("mine")]
    [Authorize(Roles = Access.Driver)]
    public Task<IReadOnlyList<DeliveryRouteDto>> Mine(CancellationToken ct) =>
        _getDeliveryRoutesByDriverId.HandleAsync(User.UserId(), ct);

    [HttpGet("{id:int}")]
    public Task<DeliveryRouteDto> Get(int id, CancellationToken ct) =>
        _getDeliveryRouteById.HandleAsync(id, ct, User.IsInRole(Access.Driver) ? User.UserId() : null);

    [HttpGet("{id:int}/geometry")]
    public async Task<RouteGeometry> Geometry(int id, [FromServices] IRouteGeometryProvider provider,
        [FromServices] RouteFlow.Application.Abstractions.Repositories.IDeliveryRouteRepository repository, CancellationToken ct)
    {
        var route = await repository.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException();
        if (User.IsInRole(Access.Driver) && route.DriverId != User.UserId())
            throw new KeyNotFoundException();
        if (route.WaypointsJson == null)
            throw new RouteFlow.Domain.BusinessConflictException("No waypoint snapshot exists for this historical route.");
        var points = System.Text.Json.JsonSerializer.Deserialize<Coordinate[]>(route.WaypointsJson)!;
        return await provider.GetGeometryAsync(points, ct);
    }

    [SerializableWrite, HttpPost("{id:int}/start")]
    [Authorize(Roles = Access.Driver)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Start(int id, CancellationToken ct)
    {
        await _startDeliveryRoute.HandleAsync(id, User.UserId(), ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/complete")]
    [Authorize(Roles = Access.Driver)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Complete(int id, CancellationToken ct)
    {
        await _completeDeliveryRoute.HandleAsync(id, User.UserId(), ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/stops/{stopId:int}/complete")]
    [Authorize(Roles = Access.Driver)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> CompleteStop(int id, int stopId, CancellationToken ct)
    {
        await _completeDeliveryStop.HandleAsync(id, stopId, User.UserId(), ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Access.Staff)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await _cancelDeliveryRoute.HandleAsync(id, ct);
        return NoContent();
    }
}
