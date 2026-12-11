namespace RouteFlow.Domain.Vehicle;

public class Vehicle
{
    private Vehicle() { }

    private Vehicle(
        string name,
        string licensePlate,
        decimal maxWeight)
    {
        Name = name;
        LicensePlate = licensePlate;
        MaxWeight = maxWeight;

        IsActive = true;

        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;
    public string LicensePlate { get; private set; } = null!;

    public decimal MaxWeight { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Vehicle Create(
        string name,
        string licensePlate,
        decimal maxWeight)
    {
        Validate(name, licensePlate, maxWeight);

        return new Vehicle(
            name.Trim(),
            licensePlate.Trim().ToUpperInvariant(),
            maxWeight);
    }

    public void Update(
        string name,
        string licensePlate,
        decimal maxWeight)
    {
        Validate(name, licensePlate, maxWeight);

        Name = name.Trim();
        LicensePlate = licensePlate.Trim().ToUpperInvariant();
        MaxWeight = maxWeight;

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        if (IsActive)
            return;
        
        IsActive = true;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;
        
        IsActive = false;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void Validate(
        string name,
        string licensePlate,
        decimal maxWeight)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(licensePlate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWeight);
        if (maxWeight >= 1_000_000_000_000_000m || decimal.Round(maxWeight, 3) != maxWeight)
            throw new ArgumentOutOfRangeException(nameof(maxWeight));
    }
}
