using RouteFlow.Domain.Delivery;

namespace RouteFlow.Application.Deliveries;

public record DeliveryRouteDto(
    int Id,
    int VehicleId,
    Guid DriverId,
    int WarehouseId,
    Guid CreatedBy,
    decimal TotalWeight,
    long TotalDistance,
    long TotalTime,
    DateTimeOffset DepartureTime,
    DateTimeOffset ReturnTime,
    DateTimeOffset? ActualDepartureTime,
    DateTimeOffset? ActualReturnTime,
    DeliveryRouteStatus Status,
    IReadOnlyList<DeliveryStopDto> Stops,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
