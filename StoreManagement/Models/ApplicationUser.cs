using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace StoreManagement.Models;

/// <summary>
/// Application identity user representing an Admin or Manager in the store system.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
