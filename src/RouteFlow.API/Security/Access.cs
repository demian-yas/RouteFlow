using System.Security.Claims;
using RouteFlow.Domain.Users;

namespace RouteFlow.API.Security;

internal static class Access
{
    internal const string Admin = nameof(UserRole.Administrator);
    internal const string Staff = Admin + "," + nameof(UserRole.Logistician);
    internal const string Driver = nameof(UserRole.Driver);

    internal static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
