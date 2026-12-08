namespace RouteFlow.Optimization.Models;

public class RouteSchedule
{
    private readonly List<RouteStop> _stops = [];
    
    public RouteSchedule(DateTimeOffset departureTime)
    {
        DepartureTime = departureTime;
        ReturnTime = departureTime;
    }
    
    public IReadOnlyList<RouteStop> Stops => _stops.AsReadOnly();

    public DateTimeOffset LastCompletionTime => _stops.LastOrDefault()?.CompletionTime ?? DepartureTime;
    
    public DateTimeOffset DepartureTime { get; private set; }

    public DateTimeOffset ReturnTime { get; private set; }

    public long TotalTime => (long)(ReturnTime - DepartureTime).TotalSeconds;

    public void AddStop(RouteStop stop, DateTimeOffset returnTime)
    {
        _stops.Add(stop);
        ReturnTime = returnTime;
    }
}