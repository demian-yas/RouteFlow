using System.ComponentModel.DataAnnotations;
using RouteFlow.Domain.Users;

namespace RouteFlow.Application.Users;

public record UserDto(Guid Id, string? Email, string FirstName, string LastName, UserRole Role,
    bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public record DriverDto(Guid Id, string FirstName, string LastName);

public record UpdateUserRequest(
    [EmailAddress, StringLength(256)] string Email,
    [StringLength(100, MinimumLength = 1)] string FirstName,
    [StringLength(100, MinimumLength = 1)] string LastName,
    UserRole Role);

public record CreateUserRequest(string Email, string FirstName, string LastName, UserRole Role, string Password);

public interface IUserDirectory
{
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<IReadOnlyList<UserDto>> GetByIdsAsync(Guid[] ids, CancellationToken ct);
    Task<UserDto> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<DriverDto>> DriversAsync(CancellationToken ct);
    Task UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct);
    Task SetActiveAsync(Guid id, Guid administratorId, bool active, CancellationToken ct);
}
