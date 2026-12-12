using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Options;
using StoreManagement.DTOs.Auth;
using StoreManagement.Models;

namespace StoreManagement.Services.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<JwtSettings> jwtOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<(bool Succeeded, AuthResponseDto? Response, string? Error)> LoginAsync(LoginRequestDto request)
    {
        var identifier = request.EmailOrUsername.Trim();
        var user = await _userManager.FindByEmailAsync(identifier)
                   ?? await _userManager.FindByNameAsync(identifier);

        if (user is null)
            return (false, null, "Invalid credentials.");

        if (!user.IsActive)
            return (false, null, "User account is deactivated.");

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return signInResult.IsLockedOut
                ? (false, null, "Account is temporarily locked due to multiple failed attempts.")
                : (false, null, "Invalid credentials.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? string.Empty;

        var (token, expiresAtUtc) = GenerateJwtToken(user, role);

        return (true, new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = ToProfileDto(user, role)
        }, null);
    }

    public async Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> RegisterUserAsync(
        RegisterUserRequestDto request)
    {
        var normalizedRole = request.Role.Trim();
        if (normalizedRole != AppRoles.Admin && normalizedRole != AppRoles.Manager)
        {
            return (false, null, [$"Role must be either '{AppRoles.Admin}' or '{AppRoles.Manager}'."]);
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(),
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return (false, null, createResult.Errors.Select(e => e.Description));

        var roleResult = await _userManager.AddToRoleAsync(user, normalizedRole);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (false, null, roleResult.Errors.Select(e => e.Description));
        }

        return (true, ToProfileDto(user, normalizedRole), []);
    }

    public async Task<UserProfileDto?> GetCurrentUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        return ToProfileDto(user, roles.FirstOrDefault() ?? string.Empty);
    }

    public async Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.UserName)
            .ToListAsync();

        var result = new List<UserProfileDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(ToProfileDto(user, roles.FirstOrDefault() ?? string.Empty));
        }

        return result;
    }

    private (string Token, DateTime ExpiresAtUtc) GenerateJwtToken(ApplicationUser user, string role)
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.Key) || Encoding.UTF8.GetByteCount(_jwtSettings.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be configured with at least 32 characters. Set it locally using 'dotnet user-secrets set \"Jwt:Key\" \"<your-32+-char-secret>\"'.");
        }

        var keyBytes = Encoding.UTF8.GetBytes(_jwtSettings.Key);
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("displayName", user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrEmpty(role))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }

    private static UserProfileDto ToProfileDto(ApplicationUser user, string role) => new()
    {
        Id = user.Id,
        UserName = user.UserName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        DisplayName = user.DisplayName,
        Role = role,
        IsActive = user.IsActive
    };
}
