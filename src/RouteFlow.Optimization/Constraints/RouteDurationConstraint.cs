namespace RouteFlow.Optimization.Constraints;

public static class RouteDurationConstraint
{
    public static bool CheckDuration(
        DateTimeOffset departureTime, 
        DateTimeOffset returnTime, 
        TimeSpan maxRouteDuration)
    {
        return returnTime <= departureTime.Add(maxRouteDuration);
    }
}