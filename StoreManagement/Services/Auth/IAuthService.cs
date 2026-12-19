using StoreManagement.DTOs.Auth;

namespace StoreManagement.Services.Auth;

public interface IAuthService
{
    Task<(bool Succeeded, AuthResponseDto? Response, string? Error)> LoginAsync(LoginRequestDto request);
    Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> RegisterUserAsync(
        RegisterUserRequestDto request,
        string? confirmationBaseUrl = null);
    Task<(bool Succeeded, string Message)> ConfirmEmailAsync(string userId, string token);
    Task<(bool Succeeded, string Message)> ResendConfirmationEmailAsync(
        string email,
        string? confirmationBaseUrl = null);
    Task<UserProfileDto?> GetCurrentUserAsync(string userId);
    Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync();
    Task<UserProfileDto?> GetUserByIdAsync(string userId);
    Task<IReadOnlyList<string>> GetAvailableRolesAsync();
    Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> UpdateUserAsync(
        string userId,
        UpdateUserRequestDto request,
        string currentAdminUserId);
    Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> AssignRolesAsync(
        string userId,
        AssignRolesRequestDto request,
        string currentAdminUserId);
    Task<(bool Succeeded, UserProfileDto? User, string Message)> SetUserLockAsync(
        string userId,
        bool shouldLock,
        string currentAdminUserId);
}
