using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Deliveries.CompleteStop;

public class CompleteDeliveryStopHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public CompleteDeliveryStopHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<DeliveryRouteDto> HandleAsync(int id, int stopId, Guid driverId, CancellationToken ct = default)
    {
        var route = await _deliveryRouteRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Delivery route {id} was not found.");

        if (route.DriverId != driverId)
            throw new KeyNotFoundException();

        var stop = route.Stops.SingleOrDefault(stop => stop.Id == stopId)
            ?? throw new KeyNotFoundException($"Stop {stopId} was not found in route {id}.");

        if (route.Status != DeliveryRouteStatus.InProgress)
            throw new BusinessConflictException("The route must be in progress.");

        if (stop.IsCompleted)
            throw new BusinessConflictException("Stop is already completed.");

        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, [route], ct);
        var order = orders[stop.OrderId];
        order.CompleteDelivery();
        stop.Complete();
        await _deliveryRouteRepository.UpdateAsync(route, ct);
        return DeliveryRouteMapping.ToDto(route, orders);
    }
}
