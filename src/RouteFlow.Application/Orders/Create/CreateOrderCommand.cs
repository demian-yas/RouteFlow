using System.ComponentModel.DataAnnotations;

namespace RouteFlow.Application.Orders.Create;

public record CreateOrderCommand([StringLength(200)] string RecipientName,
    [StringLength(30)] string RecipientPhone,
    [StringLength(500)] string Address,
    double? Latitude,
    double? Longitude,
    decimal Weight,
    DateTimeOffset DeadlineTime,
    [StringLength(1000)] string? Comment);
