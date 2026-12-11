using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Application.Users;
using RouteFlow.Application.Vehicles;
using RouteFlow.Application.Warehouses;

namespace RouteFlow.Application.Optimization.Optimize;

public record PlanOrder(int Id, string Address, Coordinate Coordinate, decimal Weight, DateTimeOffset DeadlineTime);
public record PlanStop(int SequenceNumber, PlanOrder Order, DateTimeOffset ArrivalTime, DateTimeOffset CompletionTime);
public record PlanRoute(VehicleDto Vehicle, DriverDto Driver, decimal TotalWeight, long DistanceMeters,
    DateTimeOffset DepartureTime, DateTimeOffset ReturnTime, long DurationSeconds, IReadOnlyList<PlanStop> Stops);
public record OptimizationResultDto(WarehouseDto Warehouse, int AssignedOrdersCount, int UnassignedOrdersCount,
    int UsedVehiclesCount, long TotalDistance, IReadOnlyList<PlanRoute> Routes, IReadOnlyList<PlanOrder> UnassignedOrders);
public record PreviewResponse(OptimizationResultDto Plan, string PlanHash);
public record ApproveRequest(OptimizeCommand Request, string PlanHash);
