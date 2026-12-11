namespace RouteFlow.Application.Abstractions.Routing;

public record RouteGeometry(string Type, double[][] Coordinates);
public interface IRouteGeometryProvider
{
    Task<RouteGeometry> GetGeometryAsync(IReadOnlyList<Coordinate> coordinates, CancellationToken ct);
}
