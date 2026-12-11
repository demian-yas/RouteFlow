using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RouteFlow.Application.Users;
using RouteFlow.Domain;
using RouteFlow.Domain.Users;

namespace RouteFlow.Infrastructure.Identity;

public sealed class UserDirectory : IUserDirectory
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<User> _manager;

    public UserDirectory(ApplicationDbContext db, UserManager<User> manager)
    {
        _db = db;
        _manager = manager;
    }

    private static readonly Expression<Func<User, UserDto>> Profile = u =>
        new UserDto(u.Id, u.Email, u.FirstName, u.LastName, u.Role, u.IsActive, u.CreatedAt, u.UpdatedAt);

    public async Task<IReadOnlyList<UserDto>> GetByIdsAsync(Guid[] ids, CancellationToken ct) =>
        await _db.Users.Where(u => ids.Contains(u.Id)).Select(Profile).ToListAsync(ct);

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct) =>
        await _db.Users.Where(u => u.Id == id).Select(Profile).SingleOrDefaultAsync(ct)
        ?? throw new KeyNotFoundException();

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct) =>
        await _db.Users.OrderBy(u => u.Id).Select(Profile).ToListAsync(ct);

    public async Task<IReadOnlyList<DriverDto>> DriversAsync(CancellationToken ct) =>
        await _db.Users.Where(u => u.IsActive && u.Role == UserRole.Driver)
            .OrderBy(u => u.LastName).ThenBy(u => u.Id)
            .Select(u => new DriverDto(u.Id, u.FirstName, u.LastName)).ToListAsync(ct);

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var user = new User { Id = Guid.NewGuid(), IsActive = true, CreatedAt = DateTimeOffset.UtcNow };
        SetProfile(user, request.Email, request.FirstName, request.LastName, request.Role);
        Check(await _manager.CreateAsync(user, request.Password));
        return await GetAsync(user.Id, ct);
    }

    public async Task UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await LockDirectoryAsync(_db, ct);
        var user = await FindAsync(id, ct);
        if (request.Role != UserRole.Administrator)
            await ProtectLastAdministratorAsync(user, ct);

        if (user.Role == UserRole.Driver && request.Role != user.Role)
            await EnsureDriverAvailableAsync(id, ct);
        SetProfile(user, request.Email, request.FirstName, request.LastName, request.Role);
        Check(await _manager.UpdateSecurityStampAsync(user));
        await tx.CommitAsync(ct);
    }

    public async Task SetActiveAsync(Guid id, Guid administratorId, bool active, CancellationToken ct)
    {
        if (!active && id == administratorId)
            throw new BusinessConflictException("You cannot deactivate your own account.");

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await LockDirectoryAsync(_db, ct);
        var user = await FindAsync(id, ct);
        if (!active)
            await ProtectLastAdministratorAsync(user, ct);

        if (!active && user.Role == UserRole.Driver)
            await EnsureDriverAvailableAsync(id, ct);
        user.IsActive = active;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        Check(await _manager.UpdateSecurityStampAsync(user));
        await tx.CommitAsync(ct);
    }

    private async Task EnsureDriverAvailableAsync(Guid id, CancellationToken ct)
    {
        if (await _db.DeliveryRoutes.AnyAsync(r => r.DriverId == id &&
            (r.Status == Domain.Delivery.DeliveryRouteStatus.Planned || r.Status == Domain.Delivery.DeliveryRouteStatus.InProgress), ct))
            throw new BusinessConflictException("Driver has an active route.");
    }

    internal static Task LockDirectoryAsync(ApplicationDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("LOCK TABLE users IN SHARE ROW EXCLUSIVE MODE", ct);

    private async Task<User> FindAsync(Guid id, CancellationToken ct) =>
        await _db.Users.SingleOrDefaultAsync(u => u.Id == id, ct) ?? throw new KeyNotFoundException();

    private async Task ProtectLastAdministratorAsync(User user, CancellationToken ct)
    {
        if (user.IsActive && user.Role == UserRole.Administrator &&
            !await _db.Users.AnyAsync(u => u.Id != user.Id && u.IsActive && u.Role == UserRole.Administrator, ct))
            throw new BusinessConflictException("At least one active administrator is required.");
    }

    private static void SetProfile(User user, string email, string firstName, string lastName, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        if (email.Length > 256 || firstName.Length > 100 || lastName.Length > 100 || !Enum.IsDefined(role))
            throw new ArgumentException("Invalid user profile.");

        user.Email = user.UserName = email.Trim();
        user.FirstName = firstName.Trim();
        user.LastName = lastName.Trim();
        user.Role = role;
        user.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void Check(IdentityResult result)
    {
        if (result.Succeeded)
            return;
        if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName" or "ConcurrencyFailure"))
            throw new BusinessConflictException("The account already exists or was concurrently changed.");
        throw new ArgumentException("The account details do not satisfy Identity validation rules.");
    }
}
