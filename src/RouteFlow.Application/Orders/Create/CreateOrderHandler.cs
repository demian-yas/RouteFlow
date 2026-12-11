using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Orders.Create;

public class CreateOrderHandler
{
    private readonly AddressCoordinates _coordinates;
    private readonly IOrderRepository _orderRepository;

    public CreateOrderHandler(AddressCoordinates coordinates, IOrderRepository orderRepository)
    {
        _coordinates = coordinates;
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(
        CreateOrderCommand command,
        Guid createdBy,
        CancellationToken ct = default)
    {
        var point = await _coordinates.ResolveAsync(command.Address, command.Latitude, command.Longitude,
            null, ct);
        var order = Order.Create(
            recipientName: command.RecipientName,
            recipientPhone: command.RecipientPhone,
            address: command.Address,
            latitude: point.Latitude,
            longitude: point.Longitude,
            weight: command.Weight,
            deadlineTime: command.DeadlineTime,
            comment: command.Comment,
            createdBy: createdBy);

        await _orderRepository.AddAsync(order, ct);

        return OrderDto.From(order);
    }
}
