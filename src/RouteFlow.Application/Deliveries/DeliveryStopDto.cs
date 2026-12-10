using RouteFlow.Application.Orders;

namespace RouteFlow.Application.Deliveries;

public record DeliveryStopDto(
    int Id,
    int DeliveryRouteId,
    int OrderId,
    int SequenceNumber,
    DateTimeOffset ArrivalTime,
    DateTimeOffset CompletionTime,
    DateTimeOffset? ActualCompletionTime,
    bool IsCompleted,
    OrderDto Order);
