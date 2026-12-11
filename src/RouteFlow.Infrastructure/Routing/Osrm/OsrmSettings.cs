namespace RouteFlow.Infrastructure.Routing.Osrm;

public sealed class OsrmSettings
{
    public const string SectionName = "Osrm";
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; }
    public int MaxCoordinates { get; set; }
}