using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RouteFlow.Application.Users;
using RouteFlow.Domain.Users;

namespace RouteFlow.Infrastructure.Identity;

public sealed class AdminBootstrap
{
    private readonly ApplicationDbContext _db;
    private readonly IUserDirectory _users;

    public AdminBootstrap(ApplicationDbContext db, IUserDirectory users)
    {
        _db = db;
        _users = users;
    }

    public async Task InitializeAsync(IConfiguration section, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await UserDirectory.LockDirectoryAsync(_db, ct);
        if (!await _db.Users.AnyAsync(u => u.Role == UserRole.Administrator && u.IsActive, ct))
        {
            string Required(string key) => section[key] ?? throw new InvalidOperationException($"Missing bootstrap setting {key}.");
            await _users.CreateAsync(new CreateUserRequest(Required("Email"), Required("FirstName"),
                Required("LastName"), UserRole.Administrator, Required("Password")), ct);
        }
        await tx.CommitAsync(ct);
    }
}
