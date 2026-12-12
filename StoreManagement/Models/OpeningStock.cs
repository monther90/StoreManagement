using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Enums;

namespace StoreManagement.Models;

/// <summary>
/// Auditable initial inventory setup document.
/// </summary>
[Index(nameof(ReferenceNumber), IsUnique = true)]
[Index(nameof(OpeningDate))]
public class OpeningStock
{
    [Key]
    public int OpeningStockId { get; set; }

    [Required]
    [MaxLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    public DateTime OpeningDate { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(20)")]
    public DocumentStatus Status { get; set; } = DocumentStatus.Confirmed;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<OpeningStockItem> Items { get; set; } = [];
}
