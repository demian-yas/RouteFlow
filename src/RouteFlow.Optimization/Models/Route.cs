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

    public void ReorderOrders(IReadOnlyList<Order> orders)
    {
        HashSet<int> ids = _orders.Select(o => o.Id).ToHashSet();

        if (_orders.Count != orders.Count ||
            ids.Count != _orders.Count ||
            !ids.SetEquals(orders.Select(o => o.Id)))
        {
            throw new ArgumentException(
                "The new sequence must contain the same orders.",
                nameof(orders));
        }
        
        var newOrders = orders.ToList();
        
        _orders.Clear();
        _orders.AddRange(newOrders);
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