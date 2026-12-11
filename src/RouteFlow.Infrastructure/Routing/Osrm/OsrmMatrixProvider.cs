using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RouteFlow.Application.Abstractions.Routing;

namespace RouteFlow.Infrastructure.Routing.Osrm;

public sealed class OsrmMatrixProvider : IDistanceMatrixProvider, IRouteGeometryProvider
{
    private readonly HttpClient _httpClient;
    private readonly OsrmSettings _osrmSettings;

    public OsrmMatrixProvider(
        HttpClient httpClient,
        IOptions<OsrmSettings> osrmSettings)
    {
        _httpClient = httpClient;
        _osrmSettings = osrmSettings.Value;
    }

    public async Task<DistanceMatrixResult> GetDistanceMatrixAsync(
        IReadOnlyList<Coordinate> coordinates,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        Validate(coordinates);

        var url = BuildRequestUrl(coordinates);

        try
        {
            using var response = await _httpClient.GetAsync(url, ct);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<OsrmTableResponse>(
                    cancellationToken: ct);

            if (result is null || result.Code != "Ok")
            {
                throw new InvalidDataException(
                    "OSRM did not return a successful table response.");
            }

            var distanceMatrix = ConvertMatrix(
                result.Distances,
                coordinates.Count,
                "distances");

            var timeMatrix = ConvertMatrix(
                result.Durations,
                coordinates.Count,
                "durations");

            return new DistanceMatrixResult(
                distanceMatrix,
                timeMatrix);
        }
        catch (OperationCanceledException ex)
            when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException(
                "OSRM request timed out.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                "OSRM returned invalid JSON.", ex);
        }
    }

    private record RoadRoute(RouteGeometry? Geometry);
    private record RoadResponse(string? Code, RoadRoute[]? Routes);

    public async Task<RouteGeometry> GetGeometryAsync(IReadOnlyList<Coordinate> coordinates, CancellationToken ct)
    {
        Validate(coordinates, closed: true);
        var url = $"route/v1/driving/{FormatPoints(coordinates)}?overview=full&geometries=geojson&steps=false";
        try
        {
            using var response = await _httpClient.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var road = await response.Content.ReadFromJsonAsync<RoadResponse>(cancellationToken: ct);
            if (road?.Code != "Ok" || road.Routes?.FirstOrDefault()?.Geometry is not
                { Type: "LineString", Coordinates.Length: >= 2 } geometry ||
                geometry.Coordinates.Any(p => p is not { Length: 2 } ||
                    !double.IsFinite(p[0]) || !double.IsFinite(p[1]) || Math.Abs(p[0]) > 180 || Math.Abs(p[1]) > 90))
                throw new InvalidDataException("Invalid road geometry.");
            return geometry;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException("OSRM request timed out.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Invalid OSRM response.", ex);
        }
    }

    private void Validate(
        IReadOnlyList<Coordinate> coordinates, bool closed = false)
    {
        ArgumentNullException.ThrowIfNull(coordinates);

        ArgumentOutOfRangeException.ThrowIfLessThan(
            coordinates.Count, 2);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            coordinates.Count,
            (long)_osrmSettings.MaxCoordinates + (closed ? 1 : 0));
        if (closed && (coordinates.Count < 3 || coordinates[0] != coordinates[^1]))
            throw new ArgumentException("Expected a round trip from the warehouse.");

        for (int i = 0; i < coordinates.Count; i++)
        {
            var coordinate = coordinates[i];

            ArgumentNullException.ThrowIfNull(coordinate);

            if (!double.IsFinite(coordinate.Latitude) ||
                coordinate.Latitude is < -90 or > 90)
            {
                throw new ArgumentException(
                    $"Invalid latitude at coordinate index {i}.",
                    nameof(coordinates));
            }

            if (!double.IsFinite(coordinate.Longitude) ||
                coordinate.Longitude is < -180 or > 180)
            {
                throw new ArgumentException(
                    $"Invalid longitude at coordinate index {i}.",
                    nameof(coordinates));
            }
        }
    }

    private static string BuildRequestUrl(
        IReadOnlyList<Coordinate> coordinates)
    {
        return $"table/v1/driving/{FormatPoints(coordinates)}?annotations=duration,distance";
    }

    private static string FormatPoints(IReadOnlyList<Coordinate> coordinates) =>
        string.Join(";", coordinates.Select(coordinate =>
            FormattableString.Invariant(
                $"{coordinate.Longitude:0.##########},{coordinate.Latitude:0.##########}")));

    private static int[][] ConvertMatrix(
        double?[][]? matrix,
        int expectedSize,
        string matrixName)
    {
        if (matrix is null || matrix.Length != expectedSize)
        {
            throw new InvalidDataException(
                $"Invalid OSRM {matrixName} matrix size.");
        }

        var result = new int[expectedSize][];

        for (int i = 0; i < expectedSize; i++)
        {
            var row = matrix[i];

            if (row is null || row.Length != expectedSize)
            {
                throw new InvalidDataException(
                    $"Invalid row {i} in OSRM {matrixName} matrix.");
            }

            result[i] = new int[expectedSize];

            for (int j = 0; j < expectedSize; j++)
            {
                if (row[j] is not double value ||
                    !double.IsFinite(value) ||
                    value < 0 ||
                    value > int.MaxValue)
                {
                    throw new InvalidDataException(
                        $"Invalid or unreachable OSRM {matrixName} value [{i}][{j}].");
                }

                result[i][j] = (int)Math.Ceiling(value);
            }
        }

        return result;
    }
}
