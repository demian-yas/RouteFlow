using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Evaluation;

public class RouteScheduleCalculator
{
    public static RouteSchedule CalculateSchedule(
        IEnumerable<Order> orders, 
        int[][] timeMatrix, 
        DateTimeOffset departureTime, 
        TimeSpan serviceTime)
    {
        var routeSchedule = new RouteSchedule(departureTime);
        
        DateTimeOffset scheduleTime = departureTime;
        int previousIndex = 0;
        
        foreach (var order in orders)
        {
            var arrivalTime = scheduleTime.AddSeconds(timeMatrix[previousIndex][order.MatrixIndex]);
            
            var completionTime = arrivalTime.Add(serviceTime);
            
            var lastCompletionTime = completionTime.AddSeconds(timeMatrix[order.MatrixIndex][0]);
            
            routeSchedule.AddStop(new RouteStop(order, arrivalTime, completionTime), lastCompletionTime);

            scheduleTime = completionTime;
            previousIndex = order.MatrixIndex;
        }
        
        return routeSchedule;
    }

    public static (RouteStop Stop, DateTimeOffset ReturnTime) CalculateAppendSchedule(
        DateTimeOffset lastCompletionTime, 
        int lastMatrixIndex, 
        Order newOrder,
        int[][] timeMatrix,
        TimeSpan serviceTime)
    {
        var arrivalTime = lastCompletionTime.AddSeconds(timeMatrix[lastMatrixIndex][newOrder.MatrixIndex]);
        var completionTime = arrivalTime.Add(serviceTime);

        var stop = new RouteStop(newOrder, arrivalTime, completionTime);
        
        var returnTime = completionTime.AddSeconds(timeMatrix[newOrder.MatrixIndex][0]);
        
        return (stop, returnTime);
    }
}