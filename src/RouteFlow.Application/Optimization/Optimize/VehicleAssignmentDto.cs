namespace RouteFlow.Application.Optimization.Optimize;

public sealed record VehicleAssignmentDto(
    int VehicleId,
    Guid DriverId);