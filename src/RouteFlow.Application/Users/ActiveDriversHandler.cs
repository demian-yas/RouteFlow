namespace RouteFlow.Application.Users;

public sealed class ActiveDriversHandler
{
    private readonly IUserDirectory _users;

    public ActiveDriversHandler(IUserDirectory users)
    {
        _users = users;
    }

    public Task<IReadOnlyList<DriverDto>> HandleAsync(CancellationToken ct) => _users.DriversAsync(ct);
}
