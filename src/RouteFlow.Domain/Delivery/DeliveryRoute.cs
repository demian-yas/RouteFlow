namespace RouteFlow.Domain.Delivery;

public class DeliveryRoute
{
    private readonly List<DeliveryStop> _stops = [];

    private DeliveryRoute() { }

    private DeliveryRoute(
        int vehicleId,
        Guid driverId,
        int warehouseId,
        Guid createdBy,
        decimal totalWeight,
        long totalDistance,
        DateTimeOffset departureTime,
        DateTimeOffset returnTime,
        IReadOnlyCollection<DeliveryStop> stops)
    {
        VehicleId = vehicleId;
        DriverId = driverId;
        WarehouseId = warehouseId;
        CreatedBy = createdBy;

        TotalWeight = totalWeight;
        TotalDistance = totalDistance;

        DepartureTime = departureTime.ToUniversalTime();
        ReturnTime = returnTime.ToUniversalTime();

        _stops.AddRange(stops);

        Status = DeliveryRouteStatus.Planned;

        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public int Id { get; private set; }

    public string? WaypointsJson { get; private set; }

    public int VehicleId { get; private set; }
    public Guid DriverId { get; private set; }
    public int WarehouseId { get; private set; }
    public Guid CreatedBy { get; private set; }

    public decimal TotalWeight { get; private set; }
    public long TotalDistance { get; private set; }

    public long TotalTime =>
        (long)(ReturnTime - DepartureTime).TotalSeconds;

    public DateTimeOffset DepartureTime { get; private set; }
    public DateTimeOffset ReturnTime { get; private set; }

    public DateTimeOffset? ActualDepartureTime { get; private set; }
    public DateTimeOffset? ActualReturnTime { get; private set; }

    public DeliveryRouteStatus Status { get; private set; }

    public IReadOnlyCollection<DeliveryStop> Stops => _stops.AsReadOnly();

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static DeliveryRoute Create(
        int vehicleId,
        Guid driverId,
        int warehouseId,
        Guid createdBy,
        decimal totalWeight,
        long totalDistance,
        DateTimeOffset departureTime,
        DateTimeOffset returnTime,
        IReadOnlyCollection<DeliveryStop> stops, string? waypointsJson = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vehicleId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(warehouseId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalWeight);
        ArgumentOutOfRangeException.ThrowIfNegative(totalDistance);

        ArgumentNullException.ThrowIfNull(stops);

        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver ID cannot be empty.", nameof(driverId));

        if (createdBy == Guid.Empty)
            throw new ArgumentException(
                "Creator ID cannot be empty.", nameof(createdBy));

        if (departureTime == default || returnTime <= departureTime)
            throw new ArgumentException(
                "Invalid route schedule.");

        if (stops.Count == 0)
            throw new ArgumentException(
                "Route must contain at least one stop.", nameof(stops));

        return new DeliveryRoute(
            vehicleId,
            driverId,
            warehouseId,
            createdBy,
            totalWeight,
            totalDistance,
            departureTime,
            returnTime,
            stops) { WaypointsJson = waypointsJson };
    }

    public void Start()
    {
        EnsureStatus(DeliveryRouteStatus.Planned);

        ActualDepartureTime = DateTimeOffset.UtcNow;
        Status = DeliveryRouteStatus.InProgress;

        UpdatedAt = ActualDepartureTime.Value;
    }

    public void Complete()
    {
        EnsureStatus(DeliveryRouteStatus.InProgress);

        if (_stops.Any(stop => !stop.IsCompleted))
            throw new BusinessConflictException(
                "All stops must be completed.");

        ActualReturnTime = DateTimeOffset.UtcNow;
        Status = DeliveryRouteStatus.Completed;

        UpdatedAt = ActualReturnTime.Value;
    }

    public void Cancel()
    {
        EnsureStatus(DeliveryRouteStatus.Planned);

        Status = DeliveryRouteStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureStatus(DeliveryRouteStatus expectedStatus)
    {
        if (Status != expectedStatus)
            throw new BusinessConflictException(
                $"Expected status {expectedStatus}, but current status is {Status}.");
    }
}
