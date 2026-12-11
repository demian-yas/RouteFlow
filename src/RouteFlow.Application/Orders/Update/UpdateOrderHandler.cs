using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Abstractions.Routing;

namespace RouteFlow.Application.Orders.Update;

public class UpdateOrderHandler
{
    private readonly AddressCoordinates _coordinates;
    private readonly IOrderRepository _orderRepository;

    public UpdateOrderHandler(AddressCoordinates coordinates, IOrderRepository orderRepository)
    {
        _coordinates = coordinates;
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(UpdateOrderCommand command, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Order {command.Id} was not found.");

        var point = await _coordinates.ResolveAsync(command.Address, command.Latitude, command.Longitude,
            command.Address.Trim() == order.Address ? new(order.Latitude, order.Longitude) : null, ct);
        order.Update(command.RecipientName, command.RecipientPhone, command.Address,
            point.Latitude, point.Longitude, command.Weight, command.DeadlineTime, command.Comment);
        await _orderRepository.UpdateAsync(order, ct);
        return OrderDto.From(order);
    }
}
