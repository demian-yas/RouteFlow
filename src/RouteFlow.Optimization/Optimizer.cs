using RouteFlow.Optimization.Algorithms.Greedy;
using RouteFlow.Optimization.Algorithms.LocalSearch.TwoOpt;
using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization;

public static class Optimizer
{
    public static OptimizationResult Optimize(OptimizationRequest request)
    {
        var optimization = Greedy.Optimize(request);
        
        TwoOpt.Optimize(
            optimization.Routes, 
            request.DistanceMatrix, 
            request.TimeMatrix, 
            request.ServiceTime, 
            request.MaxRouteDuration);
        
        return optimization;
    }
}