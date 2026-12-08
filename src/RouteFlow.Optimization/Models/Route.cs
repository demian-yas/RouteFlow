namespace RouteFlow.Optimization.Models;

public class Route
{
    private readonly List<Order> _orders = [];
    
    public Route(Vehicle vehicle)
    {
        Vehicle = vehicle;
    }
    
    public Vehicle Vehicle { get; }

    public IReadOnlyList<Order> Orders => _orders.AsReadOnly();

    public int LastMatrixIndexOrder => _orders.LastOrDefault()?.MatrixIndex ?? 0;

    public decimal TotalWeight { get; private set; } = 0;

    public long TotalDistance { get; set; } = 0;

    public long TotalTime { get; set; } = 0;

    public decimal RemainingCapacity => Vehicle.MaxWeight - TotalWeight;

    public void AddOrder(Order order)
    {
        _orders.Add(order);
        
        TotalWeight += order.Weight;
    }

    public void RecorderOrders(IReadOnlyList<Order> orders)
    {
    }

    public void InsertOrder(int index,Order order)
    {
        _orders.Insert(index, order);
        
        TotalWeight += order.Weight;
    }

    public void RemoveOrder(Order order)
    {
        if (_orders.Remove(order))
        {
            TotalWeight -= order.Weight;
        }
    }
}