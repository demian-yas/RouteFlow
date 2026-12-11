using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Domain;

namespace RouteFlow.Infrastructure.Routing;

public class GeocodingSettings
{
    public bool PublicDemoDataOnly { get; set; }
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string UserAgent { get; set; } = "RouteFlow/1.0";
    public int TimeoutSeconds { get; set; } = 10;
}

public sealed class NominatimGeocoder(IHttpClientFactory clients, IOptions<GeocodingSettings> settings)
    : IGeocodingProvider, IDisposable
{
    private record Match(string? Lat, string? Lon);
    private record Lookup(Coordinate? Point, string? Error);
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 2000 });
    private readonly SemaphoreSlim gate = new(1);
    private long lastRequest;

    public async Task<Coordinate> FindAsync(string address, CancellationToken ct)
    {
        if (!settings.Value.Enabled)
            throw new BusinessConflictException("Geocoding is disabled. Supply manual coordinates.");
        await gate.WaitAsync(ct);
        try
        {
            if (!cache.TryGetValue(address, out Lookup? lookup))
            {
                var delay = 1000 - (Environment.TickCount64 - lastRequest);
                if (delay > 0) await Task.Delay(TimeSpan.FromMilliseconds(delay), ct);
                using var client = clients.CreateClient("Nominatim");
                lastRequest = Environment.TickCount64;
                var matches = await client.GetFromJsonAsync<Match[]>(
                    "search?format=jsonv2&limit=2&q=" + Uri.EscapeDataString(address), ct)
                    ?? throw new InvalidDataException("Invalid geocoding response.");
                lookup = matches.Length switch
                {
                    0 => new(null, "Address was not found. Supply manual coordinates."),
                    1 => new(Parse(matches[0]), null),
                    _ => new(null, "Address is ambiguous. Supply manual coordinates.")
                };
                cache.Set(address, lookup, new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromHours(24)));
            }
            return lookup!.Point ?? throw new BusinessConflictException(lookup.Error!);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException("Geocoding timed out.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Invalid geocoding response.", ex);
        }
        finally { gate.Release(); }
    }

    private static Coordinate Parse(Match? match)
    {
        if (!double.TryParse(match?.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(match.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon) ||
            !double.IsFinite(lat) || !double.IsFinite(lon) || Math.Abs(lat) > 90 || Math.Abs(lon) > 180)
            throw new InvalidDataException("Invalid geocoding coordinates.");
        return new(lat, lon);
    }

    public void Dispose()
    {
        gate.Dispose();
        cache.Dispose();
    }
}
