using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.DTOs.Auth;
using StoreManagement.Services.Auth;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Authenticates an Admin or Manager and issues a JWT Bearer access token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var (succeeded, response, error) = await _authService.LoginAsync(request);
        if (!succeeded || response is null)
            return Unauthorized(new { message = error });

        return Ok(response);
    }

    /// <summary>
    /// Creates a new Admin or Manager account (Admin only).
    /// </summary>
    [HttpPost("register")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequestDto request)
    {
        var (succeeded, user, errors) = await _authService.RegisterUserAsync(request);
        if (!succeeded || user is null)
            return BadRequest(new { message = "User registration failed.", errors });

        return CreatedAtAction(nameof(GetMe), user);
    }

    /// <summary>
    /// Returns the authenticated user's profile and assigned role.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var profile = await _authService.GetCurrentUserAsync(userId);
        return profile is null ? Unauthorized() : Ok(profile);
    }

    /// <summary>
    /// Lists all system user accounts and their roles (Admin only).
    /// </summary>
    [HttpGet("users")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _authService.GetAllUsersAsync();
        return Ok(users);
    }
}
