using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Options;
using StoreManagement.DTOs.Auth;
using StoreManagement.Models;
using StoreManagement.Services.Email;

namespace StoreManagement.Services.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtSettings _jwtSettings;
    private readonly EmailSettings _emailSettings;
    private readonly IEmailSender _emailSender;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<JwtSettings> jwtOptions,
        IOptions<EmailSettings> emailOptions,
        IEmailSender emailSender)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _jwtSettings = jwtOptions.Value;
        _emailSettings = emailOptions.Value;
        _emailSender = emailSender;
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

        if (await _userManager.IsLockedOutAsync(user))
            return (false, null, "User account is locked. Please contact an administrator.");

        if (!user.EmailConfirmed)
            return (false, null, "Email is not confirmed yet. Please check your inbox and confirm your email.");

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return signInResult.IsLockedOut
                ? (false, null, "Account is temporarily locked due to multiple failed attempts.")
                : (false, null, "Invalid credentials.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = GenerateJwtToken(user, roles);

        return (true, new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = ToProfileDto(user, roles)
        }, null);
    }

    public async Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> RegisterUserAsync(
        RegisterUserRequestDto request,
        string? confirmationBaseUrl = null)
    {
        var rawRoles = request.Roles is { Count: > 0 }
            ? request.Roles
            : string.IsNullOrWhiteSpace(request.Role) ? [] : [request.Role];

        var (rolesValid, normalizedRoles, roleError) = NormalizeAndValidateRoles(rawRoles);
        if (!rolesValid)
            return (false, null, [roleError!]);

        var user = new ApplicationUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(),
            IsActive = true,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return (false, null, createResult.Errors.Select(e => e.Description));

        var roleResult = await _userManager.AddToRolesAsync(user, normalizedRoles);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (false, null, roleResult.Errors.Select(e => e.Description));
        }

        try
        {
            await SendConfirmationEmailAsync(user, confirmationBaseUrl);
        }
        catch (Exception ex)
        {
            await _userManager.DeleteAsync(user);
            return (false, null, [$"User was not created because confirmation email could not be sent: {ex.Message}"]);
        }

        return (true, ToProfileDto(user, normalizedRoles), []);
    }

    public async Task<(bool Succeeded, string Message)> ConfirmEmailAsync(string userId, string token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            return (false, "Invalid email confirmation link.");

        var user = await _userManager.FindByIdAsync(userId.Trim());
        if (user is null)
            return (false, "User not found.");

        if (user.EmailConfirmed)
            return (true, "Email is already confirmed.");

        string decodedToken;
        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(token.Trim());
            decodedToken = Encoding.UTF8.GetString(tokenBytes);
        }
        catch
        {
            return (false, "Invalid or malformed confirmation token.");
        }

        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
        if (!result.Succeeded)
        {
            var errorText = string.Join("; ", result.Errors.Select(e => e.Description));
            return (false, string.IsNullOrWhiteSpace(errorText) ? "Email confirmation failed." : errorText);
        }

        return (true, "Email confirmed successfully. You can now sign in.");
    }

    public async Task<(bool Succeeded, string Message)> ResendConfirmationEmailAsync(
        string email,
        string? confirmationBaseUrl = null)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return (true, "If the account exists and is unconfirmed, a confirmation email has been sent.");

        if (user.EmailConfirmed)
            return (false, "Email is already confirmed.");

        await SendConfirmationEmailAsync(user, confirmationBaseUrl);
        return (true, "Confirmation email sent. Please check your inbox.");
    }

    public async Task<UserProfileDto?> GetCurrentUserAsync(string userId)
        => await GetUserByIdAsync(userId);

    public async Task<UserProfileDto?> GetUserByIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        return ToProfileDto(user, roles);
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
            result.Add(ToProfileDto(user, roles));
        }

        return result;
    }

    public async Task<IReadOnlyList<string>> GetAvailableRolesAsync()
    {
        var roles = await _roleManager.Roles
            .AsNoTracking()
            .Where(r => r.Name != null)
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync();

        return roles;
    }

    public async Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> UpdateUserAsync(
        string userId,
        UpdateUserRequestDto request,
        string currentAdminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return (false, null, ["User not found."]);

        if (user.Id == currentAdminUserId && !request.IsActive)
            return (false, null, ["You cannot deactivate your own Admin account."]);

        var newUserName = request.UserName.Trim();
        var newEmail = request.Email.Trim();

        user.DisplayName = request.DisplayName.Trim();
        user.IsActive = request.IsActive;

        if (!string.Equals(user.UserName, newUserName, StringComparison.OrdinalIgnoreCase))
        {
            var setUserNameResult = await _userManager.SetUserNameAsync(user, newUserName);
            if (!setUserNameResult.Succeeded)
                return (false, null, setUserNameResult.Errors.Select(e => e.Description));
        }

        if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            var setEmailResult = await _userManager.SetEmailAsync(user, newEmail);
            if (!setEmailResult.Succeeded)
                return (false, null, setEmailResult.Errors.Select(e => e.Description));

            user.EmailConfirmed = true;
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return (false, null, updateResult.Errors.Select(e => e.Description));

        var roles = await _userManager.GetRolesAsync(user);
        return (true, ToProfileDto(user, roles), []);
    }

    public async Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> AssignRolesAsync(
        string userId,
        AssignRolesRequestDto request,
        string currentAdminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return (false, null, ["User not found."]);

        var (rolesValid, targetRoles, roleError) = NormalizeAndValidateRoles(request.Roles);
        if (!rolesValid)
            return (false, null, [roleError!]);

        if (user.Id == currentAdminUserId && !targetRoles.Contains(AppRoles.Admin))
            return (false, null, ["You cannot remove the Admin role from your own account."]);

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Except(targetRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var rolesToAdd = targetRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();

        if (rolesToRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
                return (false, null, removeResult.Errors.Select(e => e.Description));
        }

        if (rolesToAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded)
                return (false, null, addResult.Errors.Select(e => e.Description));
        }

        var updatedRoles = await _userManager.GetRolesAsync(user);
        return (true, ToProfileDto(user, updatedRoles), []);
    }

    public async Task<(bool Succeeded, UserProfileDto? User, string Message)> SetUserLockAsync(
        string userId,
        bool shouldLock,
        string currentAdminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return (false, null, "User not found.");

        if (shouldLock && user.Id == currentAdminUserId)
            return (false, null, "You cannot lock your own Admin account.");

        if (shouldLock)
        {
            if (!user.LockoutEnabled)
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
            }

            var lockResult = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            if (!lockResult.Succeeded)
                return (false, null, string.Join("; ", lockResult.Errors.Select(e => e.Description)));
        }
        else
        {
            var unlockResult = await _userManager.SetLockoutEndDateAsync(user, null);
            if (!unlockResult.Succeeded)
                return (false, null, string.Join("; ", unlockResult.Errors.Select(e => e.Description)));

            await _userManager.ResetAccessFailedCountAsync(user);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var message = shouldLock ? "User locked successfully." : "User unlocked successfully.";
        return (true, ToProfileDto(user, roles), message);
    }

    private static (bool IsValid, List<string> NormalizedRoles, string? Error) NormalizeAndValidateRoles(
        IEnumerable<string> rawRoles)
    {
        var allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [AppRoles.Admin] = AppRoles.Admin,
            [AppRoles.Manager] = AppRoles.Manager
        };

        var normalized = new List<string>();
        foreach (var raw in rawRoles)
        {
            var trimmed = raw?.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            if (!allowed.TryGetValue(trimmed, out var canonical))
                return (false, [], $"Invalid role '{trimmed}'. Allowed roles are '{AppRoles.Admin}' and '{AppRoles.Manager}'.");

            if (!normalized.Contains(canonical))
                normalized.Add(canonical);
        }

        if (normalized.Count == 0)
            return (false, [], $"At least one role is required ('{AppRoles.Admin}' or '{AppRoles.Manager}').");

        return (true, normalized, null);
    }

    private async Task SendConfirmationEmailAsync(ApplicationUser user, string? confirmationBaseUrl)
    {
        var rawToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));

        var baseUrl = !string.IsNullOrWhiteSpace(_emailSettings.ConfirmationUrlBase)
            ? _emailSettings.ConfirmationUrlBase.TrimEnd('/')
            : (confirmationBaseUrl?.TrimEnd('/') ?? "http://localhost:5121/confirm-email.html");

        var confirmationLink = $"{baseUrl}?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encodedToken)}";
        var encodedDisplayName = WebUtility.HtmlEncode(user.DisplayName);
        var encodedLink = WebUtility.HtmlEncode(confirmationLink);

        var htmlBody = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:600px;margin:0 auto;padding:24px;border:1px solid #e2e8f0;border-radius:10px;">
              <h2 style="color:#0f172a;margin-top:0;">Confirm your StoreManagement email</h2>
              <p>Hello <strong>{encodedDisplayName}</strong>,</p>
              <p>An administrator created your account in <strong>StoreManagement</strong>. Please confirm your email address before signing in:</p>
              <p style="margin:24px 0;">
                <a href="{encodedLink}" style="background:#2563eb;color:#ffffff;padding:12px 22px;border-radius:8px;text-decoration:none;font-weight:600;display:inline-block;">
                  Confirm Email Address
                </a>
              </p>
              <p style="color:#64748b;font-size:13px;">If the button doesn't work, copy and paste this link in your browser:</p>
              <p style="word-break:break-all;font-size:12px;color:#334155;">{encodedLink}</p>
            </div>
            """;

        await _emailSender.SendEmailAsync(
            user.Email!,
            "Confirm your StoreManagement account",
            htmlBody);
    }

    private (string Token, DateTime ExpiresAtUtc) GenerateJwtToken(ApplicationUser user, IEnumerable<string> roles)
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

        foreach (var role in roles.Where(r => !string.IsNullOrWhiteSpace(r)))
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

    private static UserProfileDto ToProfileDto(ApplicationUser user, IEnumerable<string> roles)
    {
        var isLocked = user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
        return new UserProfileDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            Roles = roles.OrderBy(r => r).ToList(),
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            IsLocked = isLocked,
            LockoutEnd = isLocked ? user.LockoutEnd : null
        };
    }
}
