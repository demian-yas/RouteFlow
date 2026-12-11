namespace RouteFlow.Application.Orders.Update;

public record UpdateOrderCommand(
    int Id,
    string RecipientName,
    string RecipientPhone,
    string Address,
    double? Latitude,
    double? Longitude,
    decimal Weight,
    DateTimeOffset DeadlineTime,
    string? Comment);
