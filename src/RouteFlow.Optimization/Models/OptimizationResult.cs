namespace RouteFlow.Optimization.Models;

public record OptimizationResult(
    IReadOnlyList<RouteResult> Routes,
    IReadOnlyList<Order> UnassignedOrders)
{
    public long TotalDistance => Routes.Sum(r => r.Route.TotalDistance);
    
    public int AssignedOrdersCount => Routes.Sum(r => r.Route.Orders.Count);
    
    public int UnassignedOrdersCount => UnassignedOrders.Count;

    public int UsedVehiclesCount => Routes.Count(r => r.Route.Orders.Count > 0);
}