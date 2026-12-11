using RouteFlow.Optimization.Models;

namespace RouteFlow.Application.Abstractions.Routing;

public interface IDistanceMatrixProvider
{
    public Task<DistanceMatrixResult> GetDistanceMatrixAsync(
        IReadOnlyList<Coordinate> coordinates,
        CancellationToken ct = default);
}