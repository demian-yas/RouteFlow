using RouteFlow.Application.Abstractions.Repositories;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Application.Users;
using RouteFlow.Application.Vehicles;
using RouteFlow.Application.Warehouses;
using RouteFlow.Domain;
using RouteFlow.Domain.Order;
using Core = RouteFlow.Optimization.Models;

namespace RouteFlow.Application.Optimization.Optimize;

public class OptimizeHandler
{
    private static readonly TimeSpan ServiceTime = TimeSpan.FromMinutes(20);

    private readonly IOrderRepository _orderRepository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IDeliveryRouteRepository _deliveryRouteRepository;
    private readonly IDistanceMatrixProvider _distanceMatrixProvider;
    private readonly IUserDirectory _userDirectory;

    public OptimizeHandler(
        IOrderRepository orderRepository,
        IVehicleRepository vehicleRepository,
        IWarehouseRepository warehouseRepository,
        IDeliveryRouteRepository deliveryRouteRepository,
        IDistanceMatrixProvider distanceMatrixProvider,
        IUserDirectory userDirectory)
    {
        _orderRepository = orderRepository;
        _vehicleRepository = vehicleRepository;
        _warehouseRepository = warehouseRepository;
        _deliveryRouteRepository = deliveryRouteRepository;
        _distanceMatrixProvider = distanceMatrixProvider;
        _userDirectory = userDirectory;
    }

    public async Task<OptimizationResultDto> HandleAsync(
        OptimizeCommand command,
        CancellationToken ct = default)
    {
        ValidateCommand(command);

        ct.ThrowIfCancellationRequested();
        var warehouse = await _warehouseRepository.GetAsync(ct) ?? throw new KeyNotFoundException();
        var orders = (await _orderRepository.GetByIdsAsync(command.OrderIds, ct)).ToDictionary(o => o.Id);
        var assignments = command.VehicleAssignments.ToDictionary(a => a.VehicleId);
        var vehicles = (await _vehicleRepository.GetByIdsAsync(assignments.Keys, ct)).ToDictionary(v => v.Id);
        var drivers = (await _userDirectory.GetByIdsAsync(assignments.Values.Select(a => a.DriverId).ToArray(), ct))
            .ToDictionary(d => d.Id);
        if (orders.Count != command.OrderIds.Count || vehicles.Count != assignments.Count || drivers.Count != assignments.Count)
            throw new KeyNotFoundException();
        if (orders.Values.Any(o => o.Status != OrderStatus.Pending) || vehicles.Values.Any(v => !v.IsActive) ||
            drivers.Values.Any(d => !d.IsActive || d.Role != Domain.Users.UserRole.Driver))
            throw new BusinessConflictException("Selected orders, vehicles or drivers are no longer available.");
        if (await _deliveryRouteRepository.HasActiveAssignmentAsync(vehicles.Keys.ToArray(), drivers.Keys.ToArray(), ct))
            throw new BusinessConflictException("A selected vehicle or driver has an active route.");

        var coordinates = new List<Coordinate> { new(warehouse.Latitude, warehouse.Longitude) };
        var inputs = new List<Core.Order>();
        var details = new Dictionary<int, PlanOrder>();
        foreach (var id in command.OrderIds)
        {
            var order = orders[id];
            var point = new Coordinate(order.Latitude, order.Longitude);
            inputs.Add(new(id, coordinates.Count, order.DeadlineTime, order.Weight));
            coordinates.Add(point);
            details.Add(id, new(id, order.Address, point, order.Weight, order.DeadlineTime));
        }

        var matrices = await _distanceMatrixProvider.GetDistanceMatrixAsync(coordinates, ct);
        var fleet = command.VehicleAssignments.Select(a => new Core.Vehicle(a.VehicleId, vehicles[a.VehicleId].MaxWeight)).ToArray();
        var result = global::RouteFlow.Optimization.Optimizer.Optimize(new(inputs, fleet, matrices.DistanceMatrix,
            matrices.TimeMatrix, command.DepartureTime.ToUniversalTime(), ServiceTime, TimeSpan.FromSeconds(command.MaxRouteDurationSeconds)));
        var routes = result.Routes.Select(r =>
        {
            var schedule = r.RouteSchedule;
            var vehicle = vehicles[r.Route.Vehicle.Id];
            var driver = drivers[assignments[vehicle.Id].DriverId];
            var stops = schedule.Stops.Select((s, i) => new PlanStop(i + 1, details[s.Order.Id], s.ArrivalTime, s.CompletionTime)).ToArray();
            return new PlanRoute(VehicleDto.From(vehicle), new(driver.Id, driver.FirstName, driver.LastName),
                r.Route.TotalWeight, r.Route.TotalDistance, schedule.DepartureTime, schedule.ReturnTime, schedule.TotalTime, stops);
        }).ToArray();
        return new(WarehouseDto.From(warehouse), result.AssignedOrdersCount, result.UnassignedOrdersCount,
            routes.Length, result.TotalDistance, routes, result.UnassignedOrders.Select(o => details[o.Id]).ToArray());
    }

    private static void ValidateCommand(OptimizeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.OrderIds);
        ArgumentNullException.ThrowIfNull(command.VehicleAssignments);

        if (command.OrderIds.Count == 0 || command.VehicleAssignments.Count == 0)
            throw new ArgumentException("Select at least one order and one vehicle.", nameof(command));

        if (command.DepartureTime == default)
            throw new ArgumentException("Departure time is required.", nameof(command));

        if (command.MaxRouteDurationSeconds <= 0)
            throw new ArgumentException("Route duration must be positive.", nameof(command));

        if (command.DepartureTime.UtcDateTime.Ticks >
            DateTime.MaxValue.Ticks - TimeSpan.FromSeconds(command.MaxRouteDurationSeconds).Ticks)
            throw new ArgumentException("Route time window is outside the supported range.", nameof(command));

        var orderIds = new HashSet<int>();
        foreach (var id in command.OrderIds)
        {
            if (id <= 0 || !orderIds.Add(id))
                throw new ArgumentException($"Invalid or duplicate order ID: {id}.", nameof(command));
        }

        var vehicleIds = new HashSet<int>();
        var driverIds = new HashSet<Guid>();
        foreach (var assignment in command.VehicleAssignments)
        {
            if (assignment is null)
                throw new ArgumentException("Vehicle assignment cannot be null.", nameof(command));

            if (assignment.VehicleId <= 0 || !vehicleIds.Add(assignment.VehicleId))
                throw new ArgumentException($"Invalid or duplicate vehicle ID: {assignment.VehicleId}.", nameof(command));

            if (assignment.DriverId == Guid.Empty || !driverIds.Add(assignment.DriverId))
                throw new ArgumentException($"Invalid or duplicate driver ID: {assignment.DriverId}.", nameof(command));
        }
    }
}
