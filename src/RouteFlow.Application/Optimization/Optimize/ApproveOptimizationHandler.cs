using System.Security.Cryptography;
using System.Text.Json;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain;
using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Optimization.Optimize;

public class ApproveOptimizationHandler(OptimizeHandler optimizer, IDeliveryRouteRepository routes, IOrderRepository orders)
{
    public static string Fingerprint(OptimizationResultDto plan) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(plan)));

    public Task<int[]> HandleAsync(ApproveRequest request, Guid actor, CancellationToken ct) =>
        routes.WithSerializableApprovalAsync(async () =>
        {
            var plan = await optimizer.HandleAsync(request.Request, ct);
            if (plan.Routes.Count == 0 || Fingerprint(plan) != request.PlanHash)
                throw new BusinessConflictException("Request a new preview before approval.");

            var depot = new Abstractions.Routing.Coordinate(plan.Warehouse.Latitude, plan.Warehouse.Longitude);
            var created = plan.Routes.Select(r => DeliveryRoute.Create(r.Vehicle.Id, r.Driver.Id, plan.Warehouse.Id,
                actor, r.TotalWeight, r.DistanceMeters, r.DepartureTime, r.ReturnTime, r.Stops.Select(s =>
                    DeliveryStop.Create(s.Order.Id, s.SequenceNumber, s.ArrivalTime, s.CompletionTime)).ToArray(),
                JsonSerializer.Serialize(r.Stops.Select(s => s.Order.Coordinate).Prepend(depot).Append(depot)))).ToArray();
            var ids = created.SelectMany(r => r.Stops.Select(s => s.OrderId)).ToArray();
            foreach (var order in await orders.GetByIdsAsync(ids, ct))
                order.Assign();
            await routes.AddRangeAsync(created, ct);
            return created.Select(r => r.Id).ToArray();
        }, ct);
}
