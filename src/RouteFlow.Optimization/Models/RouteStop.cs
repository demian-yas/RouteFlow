namespace RouteFlow.Optimization.Models;

public record RouteStop(
    Order Order, 
    DateTimeOffset ArrivalTime, 
    DateTimeOffset CompletionTime);