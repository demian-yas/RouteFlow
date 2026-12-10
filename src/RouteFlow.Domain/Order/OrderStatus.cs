namespace RouteFlow.Domain.Order;

public enum OrderStatus
{
    Pending = 1,
    Assigned = 2,
    InDelivery = 3,
    Delivered = 4,
    Cancelled = 5
}