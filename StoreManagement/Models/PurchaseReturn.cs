using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Enums;

namespace StoreManagement.Models;

/// <summary>
/// Return document against a confirmed <see cref="Purchase"/>.
/// </summary>
[Index(nameof(ReturnNumber), IsUnique = true)]
[Index(nameof(ReturnDate))]
public class PurchaseReturn
{
    [Key]
    public int PurchaseReturnId { get; set; }

    [Required]
    [MaxLength(30)]
    public string ReturnNumber { get; set; } = string.Empty;

    [Required]
    public int PurchaseId { get; set; }

    public DateTime ReturnDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(20)")]
    public DocumentStatus Status { get; set; } = DocumentStatus.Confirmed;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(PurchaseId))]
    public Purchase Purchase { get; set; } = null!;

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<PurchaseReturnItem> Items { get; set; } = [];
}
