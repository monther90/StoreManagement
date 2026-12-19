using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.Auth;

public class RegisterUserRequestDto
{
    [Required]
    [MaxLength(50)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Optional single role for backward compatibility when Roles is not supplied.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// One or more roles assigned to the new user (Admin, Manager).
    /// </summary>
    public List<string>? Roles { get; set; }
}
