using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Orders.GetById;

public class GetOrderByIdHandler
{
    private readonly IOrderRepository _orderRepository;

    public GetOrderByIdHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<OrderDto> HandleAsync(int id, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Order {id} was not found.");
        return OrderDto.From(order);
    }
}
