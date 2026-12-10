using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Orders;
using RouteFlow.Domain.Delivery;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Deliveries;

internal static class DeliveryRouteMapping
{
    internal static async Task<Dictionary<int, Order>> LoadOrdersAsync(
        IOrderRepository orderRepository,
        IReadOnlyCollection<DeliveryRoute> routes,
        CancellationToken ct)
    {
        var orderIds = routes.SelectMany(route => route.Stops)
            .Select(stop => stop.OrderId)
            .Distinct()
            .ToArray();

        if (orderIds.Length == 0)
            return [];

        var orders = await orderRepository.GetByIdsAsync(orderIds, ct);
        var ordersById = orders.ToDictionary(order => order.Id);
        foreach (var orderId in orderIds)
        {
            if (!ordersById.ContainsKey(orderId))
                throw new KeyNotFoundException($"Order {orderId} was not found.");
        }

        return ordersById;
    }

    internal static DeliveryRouteDto ToDto(DeliveryRoute route, IReadOnlyDictionary<int, Order> orders)
    {
        var stops = route.Stops.OrderBy(stop => stop.SequenceNumber)
            .Select(stop => new DeliveryStopDto(
                stop.Id, stop.DeliveryRouteId, stop.OrderId, stop.SequenceNumber,
                stop.ArrivalTime, stop.CompletionTime, stop.ActualCompletionTime,
                stop.IsCompleted, OrderDto.From(orders[stop.OrderId])))
            .ToArray();

        return new DeliveryRouteDto(
            route.Id, route.VehicleId, route.DriverId, route.WarehouseId, route.CreatedBy,
            route.TotalWeight, route.TotalDistance, route.TotalTime, route.DepartureTime,
            route.ReturnTime, route.ActualDepartureTime, route.ActualReturnTime,
            route.Status, stops, route.CreatedAt, route.UpdatedAt);
    }
}
