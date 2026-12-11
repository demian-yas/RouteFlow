namespace RouteFlow.Domain.Order;

public class Order
{
    private Order() { }

    private Order(
        string recipientName,
        string recipientPhone,
        string address,
        double latitude,
        double longitude,
        decimal weight,
        DateTimeOffset deadlineTime,
        string? comment,
        Guid createdBy)
    {
        RecipientName = recipientName;
        RecipientPhone = recipientPhone;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        Weight = weight;
        DeadlineTime = deadlineTime.ToUniversalTime();
        Comment = comment;

        Status = OrderStatus.Pending;
        CreatedBy = createdBy;

        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public int Id { get; private set; }

    public string RecipientName { get; private set; } = null!;
    public string RecipientPhone { get; private set; } = null!;

    public string Address { get; private set; } = null!;
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    public decimal Weight { get; private set; }
    public DateTimeOffset DeadlineTime { get; private set; }

    public string? Comment { get; private set; }
    public OrderStatus Status { get; private set; }

    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Order Create(
        string recipientName,
        string recipientPhone,
        string address,
        double latitude,
        double longitude,
        decimal weight,
        DateTimeOffset deadlineTime,
        string? comment,
        Guid createdBy)
    {
        Validate(
            recipientName,
            recipientPhone,
            address,
            latitude,
            longitude,
            weight,
            deadlineTime);

        if (createdBy == Guid.Empty)
            throw new ArgumentException(
                "Creator ID cannot be empty.", nameof(createdBy));

        return new Order(
            recipientName,
            recipientPhone,
            address,
            latitude,
            longitude,
            weight,
            deadlineTime,
            comment,
            createdBy);
    }

    public void Update(
        string recipientName,
        string recipientPhone,
        string address,
        double latitude,
        double longitude,
        decimal weight,
        DateTimeOffset deadlineTime,
        string? comment)
    {
        EnsureStatus(OrderStatus.Pending);

        Validate(
            recipientName,
            recipientPhone,
            address,
            latitude,
            longitude,
            weight,
            deadlineTime);

        RecipientName = recipientName;
        RecipientPhone = recipientPhone;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        Weight = weight;
        DeadlineTime = deadlineTime.ToUniversalTime();
        Comment = comment;

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Assign()
    {
        EnsureStatus(OrderStatus.Pending);

        Status = OrderStatus.Assigned;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Unassign()
    {
        EnsureStatus(OrderStatus.Assigned);

        Status = OrderStatus.Pending;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void StartDelivery()
    {
        EnsureStatus(OrderStatus.Assigned);

        Status = OrderStatus.InDelivery;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void CompleteDelivery()
    {
        EnsureStatus(OrderStatus.InDelivery);

        Status = OrderStatus.Delivered;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        EnsureStatus(OrderStatus.Pending);

        Status = OrderStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureStatus(OrderStatus expectedStatus)
    {
        if (Status != expectedStatus)
        {
            throw new BusinessConflictException(
                $"Expected status {expectedStatus}, but current status is {Status}.");
        }
    }

    private static void Validate(
        string recipientName,
        string recipientPhone,
        string address,
        double latitude,
        double longitude,
        decimal weight,
        DateTimeOffset deadlineTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientName);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientPhone);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weight);
        if (weight >= 1_000_000_000_000_000m || decimal.Round(weight, 3) != weight)
            throw new ArgumentOutOfRangeException(nameof(weight));

        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));

        if (deadlineTime <= DateTimeOffset.UtcNow)
            throw new ArgumentOutOfRangeException(nameof(deadlineTime));
    }
}
