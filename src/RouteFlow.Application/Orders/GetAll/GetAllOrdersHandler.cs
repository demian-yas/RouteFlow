using RouteFlow.Application.Abstractions.Repositories;

namespace RouteFlow.Application.Orders.GetAll;

public class GetAllOrdersHandler
{
    private readonly IOrderRepository _orderRepository;

    public GetAllOrdersHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<IReadOnlyList<OrderDto>> HandleAsync(CancellationToken ct = default)
    {
        var entities = await _orderRepository.GetAllAsync(ct);
        return entities.Select(OrderDto.From).ToArray();
    }
}
