using RouteFlow.Optimization.Evaluation;
using RouteFlow.Optimization.Models;

namespace RouteFlow.Optimization.Tests;

public class OptimizationTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;
    private static readonly int[][] Distances = [[0, 100, 5], [2, 0, 100], [100, 7, 0]];
    private static readonly int[][] Times = [[0, 1, 1], [1, 0, 1], [1, 1, 0]];

    [Theory]
    [InlineData(1201, 300)]
    [InlineData(6000, 14)]
    public void TwoOptRespectsServiceDeadlinesAndAsymmetricEdges(int firstDeadline, long expectedDistance)
    {
        Order[] orders = [new(301, 1, Start.AddSeconds(firstDeadline), 1.25m), new(902, 2, Start.AddHours(3), 2m)];
        var result = Optimizer.Optimize(new(orders, [new(6, 3.25m), new(7, 0.1m)], Distances, Times,
            Start, TimeSpan.FromMinutes(20), TimeSpan.FromHours(2)));
        var route = Assert.Single(result.Routes);
        Assert.Equal(expectedDistance, route.Route.TotalDistance);
        Assert.Equal(2403, route.RouteSchedule.TotalTime);
        Assert.Equal(new[]{301,902}, route.Route.Orders.Select(o => o.Id).Order().ToArray());
        Assert.Empty(result.UnassignedOrders);
    }

    [Theory]
    [InlineData(1200, 2000, 2)]
    [InlineData(5000, 1201, 2)]
    [InlineData(5000, 2000, 1)]
    public void RejectsInfeasibleOrders(int deadlineSeconds, int maxSeconds, int capacity)
    {
        Order order = new(99, 1, Start.AddSeconds(deadlineSeconds), 1.5m);
        var result = Optimizer.Optimize(new([order], [new(1, capacity)], Distances, Times, Start,
            TimeSpan.FromMinutes(20), TimeSpan.FromSeconds(maxSeconds)));
        Assert.Empty(result.Routes);
        Assert.Equal(order, Assert.Single(result.UnassignedOrders));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void RejectsDuplicateIdsAndInvalidMatrixIndices(int secondId, int secondIndex)
    {
        Order[] orders = [new(1, 1, Start.AddHours(2), 1), new(secondId, secondIndex, Start.AddHours(2), 1)];
        Assert.Throws<ArgumentException>(() => Optimizer.Optimize(new(orders, [new(1, 2)], Distances, Times,
            Start, TimeSpan.FromMinutes(20), TimeSpan.FromHours(2))));
    }

    [Fact]
    public void EachVehicleTakesOneIndivisibleLoad()
    {
        Order[] orders = [new(41, 1, Start.AddHours(2), 1.5m), new(63, 2, Start.AddHours(2), 1.5m)];
        var plan = Optimizer.Optimize(new(orders, [new(5, 2), new(7, 2)], Distances, Times,
            Start, TimeSpan.FromMinutes(20), TimeSpan.FromHours(2)));
        Assert.Equal(2, plan.UsedVehiclesCount);
        Assert.All(plan.Routes, r => Assert.Single(r.Route.Orders));
        Assert.Equal(orders.Select(o => o.Id), plan.Routes.SelectMany(r => r.Route.Orders.Select(o => o.Id)));
    }

    [Fact]
    public void LargeEdgesUseLongArithmetic()
    {
        int[][] distances = [[0, int.MaxValue], [int.MaxValue, 0]];
        Assert.Equal(2L * int.MaxValue, DistanceCalculator.CalculateAppendDelta(0, 1, distances));
    }
}
