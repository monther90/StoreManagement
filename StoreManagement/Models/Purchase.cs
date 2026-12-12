using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Enums;

namespace StoreManagement.Models;

/// <summary>
/// Fully received purchase invoice header.
/// </summary>
[Index(nameof(InvoiceNumber), IsUnique = true)]
[Index(nameof(PurchaseDate))]
[Index(nameof(Status))]
public class Purchase
{
    [Key]
    public int PurchaseId { get; set; }

    [Required]
    [MaxLength(30)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    public DateTime PurchaseDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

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

    [MaxLength(450)]
    public string? CancelledByUserId { get; set; }

    public DateTime? CancelledAt { get; set; }

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;

    [ForeignKey(nameof(CancelledByUserId))]
    public ApplicationUser? CancelledByUser { get; set; }

    public ICollection<PurchaseItem> Items { get; set; } = [];
    public ICollection<PurchaseReturn> PurchaseReturns { get; set; } = [];
}
