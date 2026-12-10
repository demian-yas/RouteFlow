using RouteFlow.Domain.Order;

namespace RouteFlow.Application.Orders;

public record OrderDto(
    int Id,
    string RecipientName,
    string RecipientPhone,
    string Address,
    double Latitude,
    double Longitude,
    decimal Weight,
    DateTimeOffset DeadlineTime,
    string? Comment,
    OrderStatus Status,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    internal static OrderDto From(Order order) => new(
        order.Id,
        order.RecipientName,
        order.RecipientPhone,
        order.Address,
        order.Latitude,
        order.Longitude,
        order.Weight,
        order.DeadlineTime,
        order.Comment,
        order.Status,
        order.CreatedBy,
        order.CreatedAt,
        order.UpdatedAt);
}
