using RouteFlow.Optimization.Constraints;
using RouteFlow.Optimization.Evaluation;
using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Algorithms.Greedy;

public static class Greedy
{
    public static OptimizationResult Optimize(OptimizationRequest optimizationRequest)
    {
        var orders = optimizationRequest.Orders
            .OrderBy(o => o.DeadlineTime).ToList();

        var routeResults = optimizationRequest.Vehicles
            .Select(v => new RouteResult(new Route(v), new RouteSchedule(optimizationRequest.DepartureTime)))
            .ToList();

        List<Order> unassignedOrders = [];
        
        foreach (var order in orders)
        {
            AppendCandidate? candidate = null;
            
            foreach (var routeResult in routeResults)
            {
                if (!CapacityConstraint.CanAddOrder(routeResult.Route, order))
                    continue;
                
                var routeSchedule = RouteScheduleCalculator.CalculateAppendSchedule(
                    routeResult.RouteSchedule.LastCompletionTime,
                    routeResult.Route.LastMatrixIndexOrder,
                    order,
                    optimizationRequest.TimeMatrix,
                    optimizationRequest.ServiceTime);
                
                if (!DeadlineConstraint.CheckDeadline(routeSchedule.Stop))
                    continue;

                if (!RouteDurationConstraint.CheckDuration(
                        optimizationRequest.DepartureTime,
                        routeSchedule.ReturnTime,
                        optimizationRequest.MaxRouteDuration))
                    continue;

                var distance = DistanceCalculator.CalculateAppendDelta(
                    routeResult.Route.LastMatrixIndexOrder,
                    order.MatrixIndex,
                    optimizationRequest.DistanceMatrix);

                if (candidate is null || candidate.DistanceDelta > distance)
                {
                    candidate = new AppendCandidate(
                        routeResult, 
                        distance, 
                        routeSchedule.Stop,
                        routeSchedule.ReturnTime);
                }
            }

            if (candidate is null)
            {
                unassignedOrders.Add(order);
                continue;
            }
            
            candidate.RouteResult.Route.AddOrder(order);
            candidate.RouteResult.RouteSchedule.AddStop(candidate.Stop, candidate.ReturnTime);
        }

        foreach (var routeResult in routeResults)
        {
            var totalDistance = DistanceCalculator.CalculateDistance(
                routeResult.Route.Orders, optimizationRequest.DistanceMatrix);

            routeResult.Route.TotalDistance = totalDistance;
            routeResult.Route.TotalTime = routeResult.RouteSchedule.TotalTime;
        }
        
        routeResults.RemoveAll(result => result.Route.Orders.Count == 0);
        return new OptimizationResult(routeResults, unassignedOrders);
    }
}
