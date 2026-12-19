using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.Auth;

public class UpdateUserRequestDto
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

    public bool IsActive { get; set; } = true;
}

public class AssignRolesRequestDto
{
    [Required]
    [MinLength(1)]
    public List<string> Roles { get; set; } = [];
}
