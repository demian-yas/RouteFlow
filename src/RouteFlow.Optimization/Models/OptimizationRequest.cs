namespace RouteFlow.Optimization.Models;

public record OptimizationRequest(
    IReadOnlyList<Order> Orders,
    IReadOnlyList<Vehicle> Vehicles,
    int[][] DistanceMatrix,
    int[][] TimeMatrix,
    DateTimeOffset DepartureTime,
    TimeSpan ServiceTime,
    TimeSpan MaxRouteDuration);