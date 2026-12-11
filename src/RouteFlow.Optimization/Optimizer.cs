using RouteFlow.Optimization.Algorithms.Greedy;
using RouteFlow.Optimization.Algorithms.LocalSearch.TwoOpt;
using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization;

public static class Optimizer
{
    public static OptimizationResult Optimize(OptimizationRequest request)
    {
        Validate(request);
        var optimization = Greedy.Optimize(request);
        
        TwoOpt.Optimize(
            optimization.Routes, 
            request.DistanceMatrix, 
            request.TimeMatrix, 
            request.ServiceTime, 
            request.MaxRouteDuration);
        
        return optimization;
    }

    private static void Validate(OptimizationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Orders);
        ArgumentNullException.ThrowIfNull(request.Vehicles);
        ArgumentNullException.ThrowIfNull(request.DistanceMatrix);
        ArgumentNullException.ThrowIfNull(request.TimeMatrix);
        int size = request.DistanceMatrix.Length;
        if (size == 0 || request.TimeMatrix.Length != size ||
            !ValidMatrix(request.DistanceMatrix, size) || !ValidMatrix(request.TimeMatrix, size))
            throw new ArgumentException("Expected matching, square, non-negative routing matrices.");

        var ids = new HashSet<int>();
        var indices = new HashSet<int>();
        foreach (var order in request.Orders)
        {
            if (order is null || order.Id <= 0 || order.Weight <= 0 || !ids.Add(order.Id) ||
                order.MatrixIndex <= 0 || order.MatrixIndex >= size || !indices.Add(order.MatrixIndex))
                throw new ArgumentException("Invalid or duplicate optimization order.");
        }
        var vehicles = new HashSet<int>();
        if (request.Vehicles.Any(v => v is null || v.Id <= 0 || v.MaxWeight <= 0 || !vehicles.Add(v.Id)))
            throw new ArgumentException("Invalid or duplicate optimization vehicle.");
        if (request.ServiceTime < TimeSpan.Zero || request.MaxRouteDuration <= TimeSpan.Zero)
            throw new ArgumentException("Invalid route timing constraints.");
    }

    private static bool ValidMatrix(int[][] matrix, int size) =>
        matrix.All(row => row?.Length == size && row.All(value => value >= 0));
}
