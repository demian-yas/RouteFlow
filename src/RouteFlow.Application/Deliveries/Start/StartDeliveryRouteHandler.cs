using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Deliveries.Start;

public class StartDeliveryRouteHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public StartDeliveryRouteHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<DeliveryRouteDto> HandleAsync(int id, Guid driverId, CancellationToken ct = default)
    {
        var route = await _deliveryRouteRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Delivery route {id} was not found.");

        if (route.DriverId != driverId)
            throw new KeyNotFoundException();

        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, [route], ct);
        if (orders.Values.Any(order => order.Status != OrderStatus.Assigned))
            throw new BusinessConflictException("All route orders must be assigned.");

        route.Start();
        foreach (var order in orders.Values)
            order.StartDelivery();

        await _deliveryRouteRepository.UpdateAsync(route, ct);
        return DeliveryRouteMapping.ToDto(route, orders);
    }
}
