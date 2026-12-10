using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Orders.Cancel;

public class CancelOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public CancelOrderHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Order {id} was not found.");
        order.Cancel();
        await _orderRepository.UpdateAsync(order, ct);
        return OrderDto.From(order);
    }
}
