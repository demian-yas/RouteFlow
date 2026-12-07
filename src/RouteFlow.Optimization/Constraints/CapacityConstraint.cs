using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Constraints;

public static class CapacityConstraint
{
    public static bool CanAddOrder(Route route, Order newOrder)
    {
        return route.RemainingCapacity >= newOrder.Weight;
    }
}