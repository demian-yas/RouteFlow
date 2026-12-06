using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Algorithms.Greedy;

public class Greedy
{
    private Greedy(int[][] distanceMatrix, int[][] timeMatrix, List<Vehicle> vehicles, List<Order> order)
    {
        DistanceMatrix = distanceMatrix;
        TimeMatrix = timeMatrix;
        Vehicles = vehicles;
        Orders = order;
    }
    
    public int[][] DistanceMatrix { get; private set; }
    public int[][] TimeMatrix { get; private set; }
    public List<Vehicle> Vehicles { get; private set; }
    public List<Order> Orders { get; private set; }


    public static Greedy Create(
        int[][] distanceMatrix, 
        int[][] timeMatrix, 
        IEnumerable<Vehicle> vehicles, 
        IEnumerable<Order> order)
    {
        // Должны быть проверки

        var vehicleList = vehicles.ToList();
        var orderList = order.OrderBy(o => o.DeadlineTime).ToList();
        
        var greedy = new Greedy(distanceMatrix, timeMatrix, vehicleList, orderList);
        
        return greedy;
    }

    //public Dictionary<int, Result> Optimize()
    //{
    //    
    //}
}