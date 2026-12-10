namespace RouteFlow.Domain.Warehouse;

public class Warehouse
{
    private Warehouse() { }

    private Warehouse(
        string name,
        string address,
        double latitude,
        double longitude)
    {
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;

        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;
    public string Address { get; private set; } = null!;

    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Warehouse Create(
        string name,
        string address,
        double latitude,
        double longitude)
    {
        Validate(name, address, latitude, longitude);

        return new Warehouse(
            name.Trim(),
            address.Trim(),
            latitude,
            longitude);
    }

    public void Update(
        string name,
        string address,
        double latitude,
        double longitude)
    {
        Validate(name, address, latitude, longitude);

        Name = name.Trim();
        Address = address.Trim();
        Latitude = latitude;
        Longitude = longitude;

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void Validate(
        string name,
        string address,
        double latitude,
        double longitude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));
    }
}