using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouteFlow.API.Security;
using RouteFlow.Application.Users;

namespace RouteFlow.API.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public sealed class AuthController : ControllerBase
{
    private readonly TokenService _tokenService;
    private readonly IUserDirectory _users;

    public AuthController(
        TokenService tokenService,
        IUserDirectory users)
    {
        _tokenService = tokenService;
        _users = users;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AccessTokenDto>> Login(LoginRequest request, CancellationToken ct)
    {
        var token = await _tokenService.LoginAsync(request, ct);
        if (token is null)
            return Challenge();

        return Ok(token);
    }

    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => _users.GetAsync(User.UserId(), ct);
}
