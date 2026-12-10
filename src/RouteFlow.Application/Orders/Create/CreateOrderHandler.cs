using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Orders.Create;

public class CreateOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public CreateOrderHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(
        CreateOrderCommand command,
        Guid createdBy,
        CancellationToken ct = default)
    {
        var order = Order.Create(
            recipientName: command.RecipientName,
            recipientPhone: command.RecipientPhone,
            address: command.Address,
            latitude: command.Latitude,
            longitude: command.Longitude,
            weight: command.Weight,
            deadlineTime: command.DeadlineTime,
            comment: command.Comment,
            createdBy: createdBy);

        await _orderRepository.AddAsync(order, ct);

        return OrderDto.From(order);
    }
}
