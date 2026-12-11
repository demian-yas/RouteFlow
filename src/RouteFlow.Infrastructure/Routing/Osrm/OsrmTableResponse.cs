using System.Text.Json.Serialization;

namespace RouteFlow.Infrastructure.Routing.Osrm;

public record OsrmTableResponse(
    [property: JsonPropertyName("code")]
    string? Code,
    [property: JsonPropertyName("distances")]
    double?[][]? Distances,
    [property: JsonPropertyName("durations")]
    double?[][]? Durations);