using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Deliveries.GetAll;

public class GetAllDeliveryRoutesHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public GetAllDeliveryRoutesHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<IReadOnlyList<DeliveryRouteDto>> HandleAsync(CancellationToken ct = default)
    {
        var routes = await _deliveryRouteRepository.GetAllAsync(ct);
        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, routes, ct);
        return routes.Select(route => DeliveryRouteMapping.ToDto(route, orders)).ToArray();
    }
}
