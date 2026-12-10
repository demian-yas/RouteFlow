using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RouteFlow.Infrastructure;
using RouteFlow.Infrastructure.Identity;

namespace RouteFlow.API.Security;

public record LoginRequest(string Email, string Password);
public record AccessTokenDto(string AccessToken, DateTimeOffset ExpiresAt);

public sealed class TokenService
{
    private readonly JwtSettings _settings;
    private readonly UserManager<User> _users;
    private readonly SignInManager<User> _signIn;

    public TokenService(IOptions<JwtSettings> settings, UserManager<User> users, SignInManager<User> signIn)
    {
        _settings = settings.Value;
        _users = users;
        _signIn = signIn;
    }

    public async Task<AccessTokenDto?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = _users.NormalizeEmail(request.Email.Trim());
        var user = await _users.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == email, ct);
        if (user is null || !user.IsActive ||
            !(await _signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
            return null;

        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(_settings.LifetimeMinutes);
        var claims = new Claim[]
        {
            new("sub", user.Id.ToString()), new("email", user.Email!), new("role", user.Role.ToString()),
            new("ver", TokenVersion(user)), new("jti", Guid.NewGuid().ToString())
        };
        var jwt = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims, now.UtcDateTime,
            expires.UtcDateTime, new SigningCredentials(_settings.SigningKey(), SecurityAlgorithms.HmacSha256));
        return new AccessTokenDto(new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }

    public static async Task ValidateAccountAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        if (!Guid.TryParse(principal.FindFirstValue("sub"), out var id))
        {
            context.Fail("Invalid subject.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, context.HttpContext.RequestAborted);
        if (user is null || !user.IsActive || (user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow) ||
            principal.FindFirstValue("role") != user.Role.ToString() || principal.FindFirstValue("ver") != TokenVersion(user))
            context.Fail("Invalid account.");
    }

    private static string TokenVersion(User user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.SecurityStamp!)));
}
