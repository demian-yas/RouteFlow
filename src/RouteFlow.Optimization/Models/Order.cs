namespace RouteFlow.Optimization.Models;

public record Order(int Id, int MatrixIndex, DateTimeOffset DeadlineTime, decimal Weight);