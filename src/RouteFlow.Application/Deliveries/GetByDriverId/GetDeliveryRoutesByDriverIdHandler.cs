using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Deliveries.GetByDriverId;

public class GetDeliveryRoutesByDriverIdHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public GetDeliveryRoutesByDriverIdHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<IReadOnlyList<DeliveryRouteDto>> HandleAsync(Guid driverId, CancellationToken ct = default)
    {
        var routes = await _deliveryRouteRepository.GetByDriverIdAsync(driverId, ct);
        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, routes, ct);
        return routes.Select(route => DeliveryRouteMapping.ToDto(route, orders)).ToArray();
    }
}
