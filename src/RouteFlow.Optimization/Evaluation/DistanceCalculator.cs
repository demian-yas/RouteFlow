using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Evaluation;

public class DistanceCalculator
{
    public static long CalculateDistance(
        IEnumerable<Order> orders, 
        int[][] distanceMatrix)
    {
        long distance = 0;
        
        int previousIndex = 0;

        foreach (var order in orders)
        {
            distance += distanceMatrix[previousIndex][order.MatrixIndex];
            previousIndex = order.MatrixIndex;
        }

        distance += distanceMatrix[previousIndex][0];
        
        return distance;
    }

    public static long CalculateAppendDelta(
        int lastMatrixIndex, 
        int newMatrixIndex, 
        int[][] distanceMatrix)
    {
        return distanceMatrix[lastMatrixIndex][newMatrixIndex] + 
               distanceMatrix[newMatrixIndex][0] - 
               distanceMatrix[lastMatrixIndex][0];
    }
}