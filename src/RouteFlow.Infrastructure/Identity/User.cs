using Microsoft.AspNetCore.Identity;
using RouteFlow.Domain.Users;

namespace RouteFlow.Infrastructure.Identity;

public sealed class User : IdentityUser<Guid>
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
