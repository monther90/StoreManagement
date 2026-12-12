using StoreManagement.DTOs.Auth;

namespace StoreManagement.Services.Auth;

public interface IAuthService
{
    Task<(bool Succeeded, AuthResponseDto? Response, string? Error)> LoginAsync(LoginRequestDto request);
    Task<(bool Succeeded, UserProfileDto? User, IEnumerable<string> Errors)> RegisterUserAsync(RegisterUserRequestDto request);
    Task<UserProfileDto?> GetCurrentUserAsync(string userId);
    Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync();
}
