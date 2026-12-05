namespace RouteFlow.Optimization.Models;

public record Order(int Id, DateTime DeadlineTime, int Weight, double Latitude, double Longitude);