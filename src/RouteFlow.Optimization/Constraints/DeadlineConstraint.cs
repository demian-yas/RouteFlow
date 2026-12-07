using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Constraints;

public static class DeadlineConstraint
{
    public static bool CheckDeadline(RouteStop stop)
    {
        return stop.Order.DeadlineTime >= stop.CompletionTime;
    }
}