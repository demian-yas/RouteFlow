using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Orders;
using RouteFlow.Application.Orders.GetById;
using RouteFlow.Application.Orders.GetAll;
using RouteFlow.Application.Orders.Create;
using RouteFlow.Application.Orders.Update;
using RouteFlow.Application.Orders.Cancel;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = Access.Staff)]
public sealed class OrdersController : ControllerBase
{
    private readonly GetOrderByIdHandler _getOrderById;
    private readonly GetAllOrdersHandler _getAllOrders;
    private readonly CreateOrderHandler _createOrder;
    private readonly UpdateOrderHandler _updateOrder;
    private readonly CancelOrderHandler _cancelOrder;

    public OrdersController(
        GetOrderByIdHandler getOrderById,
        GetAllOrdersHandler getAllOrders,
        CreateOrderHandler createOrder,
        UpdateOrderHandler updateOrder,
        CancelOrderHandler cancelOrder)
    {
        _getOrderById = getOrderById;
        _getAllOrders = getAllOrders;
        _createOrder = createOrder;
        _updateOrder = updateOrder;
        _cancelOrder = cancelOrder;
    }

    [HttpGet("{id:int}")]
    public Task<OrderDto> Get(int id, CancellationToken ct) =>
        _getOrderById.HandleAsync(id, ct);

    [HttpGet]
    public Task<IReadOnlyList<OrderDto>> List(CancellationToken ct) => _getAllOrders.HandleAsync(ct);

    [HttpPost]
    [ProducesResponseType<OrderDto>(201)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderCommand command, CancellationToken ct)
    {
        var result = await _createOrder.HandleAsync(command, User.UserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [SerializableWrite, HttpPut("{id:int}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(int id, CreateOrderCommand command, CancellationToken ct)
    {
        await _updateOrder.HandleAsync(new UpdateOrderCommand(id,
            command.RecipientName, command.RecipientPhone, command.Address, command.Latitude, command.Longitude, command.Weight, command.DeadlineTime, command.Comment), ct);
        return NoContent();
    }

    [SerializableWrite, HttpPost("{id:int}/cancel")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await _cancelOrder.HandleAsync(id, ct);
        return NoContent();
    }
}
