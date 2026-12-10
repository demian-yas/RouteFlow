using RouteFlow.Domain;
using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Deliveries.Complete;

public class CompleteDeliveryRouteHandler
{
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IOrderRepository _orderRepository;

    public CompleteDeliveryRouteHandler(IDeliveryRouteRepository deliveryRouteRepository,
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
        route.Complete();
        await _deliveryRouteRepository.UpdateAsync(route, ct);
        return DeliveryRouteMapping.ToDto(route, orders);
    }
}
