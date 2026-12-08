namespace RouteFlow.Optimization.Models;

public record AppendCandidate(RouteResult RouteResult, long DistanceDelta, RouteStop Stop, DateTimeOffset ReturnTime);
