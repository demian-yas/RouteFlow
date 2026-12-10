namespace RouteFlow.Domain.Delivery;

public class DeliveryStop
{
    private DeliveryStop() { }

    private DeliveryStop(
        int orderId,
        int sequenceNumber,
        DateTimeOffset arrivalTime,
        DateTimeOffset completionTime)
    {
        OrderId = orderId;
        SequenceNumber = sequenceNumber;

        ArrivalTime = arrivalTime.ToUniversalTime();
        CompletionTime = completionTime.ToUniversalTime();
    }

    public int Id { get; private set; }

    public int DeliveryRouteId { get; private set; }
    public int OrderId { get; private set; }

    public int SequenceNumber { get; private set; }

    public DateTimeOffset ArrivalTime { get; private set; }
    public DateTimeOffset CompletionTime { get; private set; }

    public DateTimeOffset? ActualCompletionTime { get; private set; }

    public bool IsCompleted => ActualCompletionTime.HasValue;

    public static DeliveryStop Create(
        int orderId,
        int sequenceNumber,
        DateTimeOffset arrivalTime,
        DateTimeOffset completionTime)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(orderId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequenceNumber);

        if (arrivalTime == default || completionTime <= arrivalTime)
        {
            throw new ArgumentException("Invalid stop schedule.");
        }

        return new DeliveryStop(
            orderId,
            sequenceNumber,
            arrivalTime,
            completionTime);
    }

    public void Complete()
    {
        if (IsCompleted)
        {
            throw new InvalidOperationException(
                "Stop is already completed.");
        }

        ActualCompletionTime = DateTimeOffset.UtcNow;
    }
}