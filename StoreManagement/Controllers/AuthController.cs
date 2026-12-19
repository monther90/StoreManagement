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
    /// Creates a new user account with one or more roles and sends an email confirmation link (Admin only).
    /// </summary>
    [HttpPost("register")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequestDto request)
    {
        var confirmUrl = BuildConfirmationPageUrl();
        var (succeeded, user, errors) = await _authService.RegisterUserAsync(request, confirmUrl);
        if (!succeeded || user is null)
            return BadRequest(new { message = "User registration failed.", errors });

        return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, user);
    }

    /// <summary>
    /// Confirms a user's email address from query parameters (direct link click).
    /// </summary>
    [HttpGet("confirm-email")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmailQuery([FromQuery] string userId, [FromQuery] string token)
    {
        var (succeeded, message) = await _authService.ConfirmEmailAsync(userId, token);
        return succeeded ? Ok(new { message }) : BadRequest(new { message });
    }

    /// <summary>
    /// Confirms a user's email address from the confirmation frontend page.
    /// </summary>
    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequestDto request)
    {
        var (succeeded, message) = await _authService.ConfirmEmailAsync(request.UserId, request.Token);
        return succeeded ? Ok(new { message }) : BadRequest(new { message });
    }

    /// <summary>
    /// Resends the email confirmation link for an unconfirmed user account.
    /// </summary>
    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequestDto request)
    {
        var confirmUrl = BuildConfirmationPageUrl();
        var (succeeded, message) = await _authService.ResendConfirmationEmailAsync(request.Email, confirmUrl);
        return succeeded ? Ok(new { message }) : BadRequest(new { message });
    }

    /// <summary>
    /// Returns the authenticated user's profile and assigned roles.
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
    /// Lists all available V1 roles (Admin only).
    /// </summary>
    [HttpGet("roles")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _authService.GetAvailableRolesAsync();
        return Ok(roles);
    }

    /// <summary>
    /// Lists all system user accounts and their roles/lock status (Admin only).
    /// </summary>
    [HttpGet("users")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _authService.GetAllUsersAsync();
        return Ok(users);
    }

    /// <summary>
    /// Gets a specific user by id (Admin only).
    /// </summary>
    [HttpGet("users/{id}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(string id)
    {
        var user = await _authService.GetUserByIdAsync(id);
        return user is null ? NotFound(new { message = "User not found." }) : Ok(user);
    }

    /// <summary>
    /// Updates a user's profile information and active status (Admin only).
    /// </summary>
    [HttpPut("users/{id}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserRequestDto request)
    {
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var (succeeded, user, errors) = await _authService.UpdateUserAsync(id, request, currentAdminId);
        if (!succeeded || user is null)
        {
            var errorList = errors.ToList();
            if (errorList.Contains("User not found."))
                return NotFound(new { message = "User not found." });

            return BadRequest(new { message = "Failed to update user.", errors = errorList });
        }

        return Ok(user);
    }

    /// <summary>
    /// Assigns one or more roles to an existing user (Admin only).
    /// </summary>
    [HttpPut("users/{id}/roles")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRoles(string id, [FromBody] AssignRolesRequestDto request)
    {
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var (succeeded, user, errors) = await _authService.AssignRolesAsync(id, request, currentAdminId);
        if (!succeeded || user is null)
        {
            var errorList = errors.ToList();
            if (errorList.Contains("User not found."))
                return NotFound(new { message = "User not found." });

            return BadRequest(new { message = "Failed to assign roles.", errors = errorList });
        }

        return Ok(user);
    }

    /// <summary>
    /// Locks a user account to block sign-in immediately (Admin only).
    /// </summary>
    [HttpPatch("users/{id}/lock")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LockUser(string id)
    {
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var (succeeded, user, message) = await _authService.SetUserLockAsync(id, true, currentAdminId);
        if (!succeeded || user is null)
            return message == "User not found." ? NotFound(new { message }) : BadRequest(new { message });

        return Ok(new { message, user });
    }

    /// <summary>
    /// Unlocks a locked user account (Admin only).
    /// </summary>
    [HttpPatch("users/{id}/unlock")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnlockUser(string id)
    {
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var (succeeded, user, message) = await _authService.SetUserLockAsync(id, false, currentAdminId);
        if (!succeeded || user is null)
            return message == "User not found." ? NotFound(new { message }) : BadRequest(new { message });

        return Ok(new { message, user });
    }

    private string BuildConfirmationPageUrl()
        => $"{Request.Scheme}://{Request.Host}/confirm-email.html";
}
