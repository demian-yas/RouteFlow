using Microsoft.IdentityModel.Tokens;

namespace RouteFlow.API.Security;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string Key { get; set; } = "";
    public int LifetimeMinutes { get; set; } = 30;

    internal bool IsValid()
    {
        Span<byte> buffer = stackalloc byte[128];
        return Convert.TryFromBase64String(Key, buffer, out var length) && length >= 32 &&
            LifetimeMinutes is >= 1 and <= 1440 &&
            !string.IsNullOrWhiteSpace(Issuer) && !string.IsNullOrWhiteSpace(Audience);
    }

    internal SymmetricSecurityKey SigningKey() => new(Convert.FromBase64String(Key));
}
