using RouteFlow.Domain;

namespace RouteFlow.Application.Abstractions.Routing;

public interface IGeocodingProvider
{
    Task<Coordinate> FindAsync(string address, CancellationToken ct);
}

public class AddressCoordinates(IGeocodingProvider provider)
{
    public async Task<Coordinate> ResolveAsync(string address, double? latitude, double? longitude,
        Coordinate? existing, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        if (latitude == null && longitude == null)
            return existing ?? await provider.FindAsync(address.Trim(), ct);
        if (latitude is not double lat || longitude is not double lon || !double.IsFinite(lat) ||
            !double.IsFinite(lon) || Math.Abs(lat) > 90 || Math.Abs(lon) > 180)
            throw new ArgumentException("Supply both valid coordinates.");
        return new(lat, lon);
    }
}
