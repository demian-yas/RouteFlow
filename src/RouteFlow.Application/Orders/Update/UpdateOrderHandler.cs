using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Orders.Update;

public class UpdateOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public UpdateOrderHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(UpdateOrderCommand command, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Order {command.Id} was not found.");

        order.Update(command.RecipientName, command.RecipientPhone, command.Address,
            command.Latitude, command.Longitude, command.Weight, command.DeadlineTime, command.Comment);
        await _orderRepository.UpdateAsync(order, ct);
        return OrderDto.From(order);
    }
}
