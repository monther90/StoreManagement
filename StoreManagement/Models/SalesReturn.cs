using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Enums;

namespace StoreManagement.Models;

/// <summary>
/// Return document against a confirmed <see cref="Sale"/> (accepted into sellable stock).
/// </summary>
[Index(nameof(ReturnNumber), IsUnique = true)]
[Index(nameof(ReturnDate))]
public class SalesReturn
{
    [Key]
    public int SalesReturnId { get; set; }

    [Required]
    [MaxLength(30)]
    public string ReturnNumber { get; set; } = string.Empty;

    [Required]
    public int SaleId { get; set; }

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

    [ForeignKey(nameof(SaleId))]
    public Sale Sale { get; set; } = null!;

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<SalesReturnItem> Items { get; set; } = [];
}
