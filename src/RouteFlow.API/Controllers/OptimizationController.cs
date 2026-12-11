using RouteFlow.Application.Abstractions.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Optimization.Optimize;

namespace RouteFlow.API.Controllers;

[ApiController, Route("api/optimization"), Authorize(Roles = Access.Staff)]
public class OptimizationController(OptimizeHandler optimizer, ApproveOptimizationHandler approve) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<PreviewResponse> Preview(OptimizeCommand request, CancellationToken ct)
    {
        var plan = await optimizer.HandleAsync(request, ct);
        return new(plan, ApproveOptimizationHandler.Fingerprint(plan));
    }

    [HttpPost("geometry")]
    public async Task<RouteGeometry> Geometry(Coordinate[] coordinates, [FromServices] IRouteGeometryProvider provider,
        [FromServices] RouteFlow.Application.Warehouses.Get.GetWarehouseHandler getWarehouse, CancellationToken ct)
    {
        var warehouse = await getWarehouse.HandleAsync(ct);
        var depot = new Coordinate(warehouse.Latitude, warehouse.Longitude);
        if (coordinates.Length < 3 || coordinates[0] != depot || coordinates[^1] != depot)
            throw new ArgumentException("Expected a route starting and ending at the warehouse.");
        return await provider.GetGeometryAsync(coordinates, ct);
    }

    [HttpPost("approve")]
    public Task<int[]> Approve(ApproveRequest request, CancellationToken ct) => approve.HandleAsync(request, User.UserId(), ct);
}
