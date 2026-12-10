using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Users;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly IUserDirectory _users;
    private readonly ActiveDriversHandler _activeDrivers;

    public UsersController(
        IUserDirectory users,
        ActiveDriversHandler activeDrivers)
    {
        _users = users;
        _activeDrivers = activeDrivers;
    }

    [HttpPost]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType<UserDto>(201)]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await _users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpGet]
    [Authorize(Roles = Access.Admin)]
    public Task<IReadOnlyList<UserDto>> List(CancellationToken ct) => _users.ListAsync(ct);

    [HttpGet("{id:guid}")]
    [Authorize(Roles = Access.Admin)]
    public Task<UserDto> Get(Guid id, CancellationToken ct) => _users.GetAsync(id, ct);

    [HttpGet("active-drivers")]
    [Authorize(Roles = Access.Staff)]
    public Task<IReadOnlyList<DriverDto>> ActiveDrivers(CancellationToken ct) => _activeDrivers.HandleAsync(ct);

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        await _users.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await _users.SetActiveAsync(id, User.UserId(), true, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = Access.Admin)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _users.SetActiveAsync(id, User.UserId(), false, ct);
        return NoContent();
    }
}
