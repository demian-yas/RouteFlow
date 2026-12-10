using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Deliveries.Cancel;

public class CancelDeliveryRouteHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public CancelDeliveryRouteHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<DeliveryRouteDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var route = await _deliveryRouteRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Delivery route {id} was not found.");

        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, [route], ct);
        if (orders.Values.Any(order => order.Status != OrderStatus.Assigned))
            throw new BusinessConflictException("All route orders must be assigned.");

        route.Cancel();
        foreach (var order in orders.Values)
            order.Unassign();

        await _deliveryRouteRepository.UpdateAsync(route, ct);
        return DeliveryRouteMapping.ToDto(route, orders);
    }
}
