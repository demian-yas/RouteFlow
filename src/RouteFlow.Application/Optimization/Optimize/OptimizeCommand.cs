namespace RouteFlow.Application.Optimization.Optimize;

public record OptimizeCommand(
    IReadOnlyList<int> OrderIds,
    IReadOnlyList<VehicleAssignmentDto> VehicleAssignments,
    DateTimeOffset DepartureTime,
    int MaxRouteDurationSeconds);