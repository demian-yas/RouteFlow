using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Deliveries.GetById;

public class GetDeliveryRouteByIdHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public GetDeliveryRouteByIdHandler(IDeliveryRouteRepository deliveryRouteRepository,
        IOrderRepository orderRepository)
    {
        _deliveryRouteRepository = deliveryRouteRepository;
        _orderRepository = orderRepository;
    }

    public async Task<DeliveryRouteDto> HandleAsync(int id, CancellationToken ct = default, Guid? driverId = null)
    {
        var route = await _deliveryRouteRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Delivery route {id} was not found.");
        if (driverId.HasValue && route.DriverId != driverId.Value)
            throw new KeyNotFoundException();

        var orders = await DeliveryRouteMapping.LoadOrdersAsync(_orderRepository, [route], ct);
        return DeliveryRouteMapping.ToDto(route, orders);
    }
}
