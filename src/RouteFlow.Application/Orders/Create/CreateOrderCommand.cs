namespace RouteFlow.Application.Orders.Create;

public record CreateOrderCommand(string RecipientName,
    string RecipientPhone,
    string Address,
    double Latitude,
    double Longitude,
    decimal Weight,
    DateTimeOffset DeadlineTime,
    string? Comment);