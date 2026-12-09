using RouteFlow.Optimization.Constraints;
using RouteFlow.Optimization.Evaluation;
using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Algorithms.LocalSearch.TwoOpt;

public static class TwoOpt
{
    public static void Optimize(
        IReadOnlyList<RouteResult> routeResults,
        int[][] distanceMatrix,
        int[][] timeMatrix,
        TimeSpan serviceTime,
        TimeSpan maxRouteDuration)
    {
        foreach (var routeResult in routeResults)
        {
            OptimizeRoute(
                routeResult,
                distanceMatrix,
                timeMatrix,
                serviceTime,
                maxRouteDuration);
        }
    }

    public static void OptimizeRoute(
        RouteResult routeResult,
        int[][] distanceMatrix,
        int[][] timeMatrix,
        TimeSpan serviceTime,
        TimeSpan maxRouteDuration)
    {
        int countOfOrders = routeResult.Route.Orders.Count;

        while (true)
        {
            TwoOptCandidate? candidate = null;
            long bestDistance = routeResult.Route.TotalDistance;

            for (int i = 0; i < countOfOrders - 1; i++)
            {
                for (int j = i + 1; j < countOfOrders; j++)
                {
                    var orders = routeResult.Route.Orders.ToList();

                    orders.Reverse(i, j - i + 1);

                    var distance = DistanceCalculator.CalculateDistance(
                        orders,
                        distanceMatrix);

                    if (bestDistance <= distance)
                        continue;

                    var schedule = RouteScheduleCalculator.CalculateSchedule(
                        orders,
                        timeMatrix,
                        routeResult.RouteSchedule.DepartureTime,
                        serviceTime);

                    if (!RouteDurationConstraint.CheckDuration(
                            schedule.DepartureTime,
                            schedule.ReturnTime,
                            maxRouteDuration))
                        continue;

                    if (!schedule.Stops.All(DeadlineConstraint.CheckDeadline))
                        continue;

                    bestDistance = distance;

                    candidate = new TwoOptCandidate(
                        orders,
                        distance,
                        schedule);
                }
            }

            if (candidate is null)
                break;

            routeResult.Route.ReorderOrders(candidate.Orders);
            routeResult.RouteSchedule.UpdateSchedule(candidate.RouteSchedule);
            routeResult.Route.TotalDistance = candidate.Distance;
            routeResult.Route.TotalTime = candidate.RouteSchedule.TotalTime;
        }
    }
}