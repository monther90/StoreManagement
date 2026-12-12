using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Enums;

namespace StoreManagement.Models;

/// <summary>
/// Immutable stock ledger entry linked to exactly one source line item.
/// </summary>
[Index(nameof(ProductId), nameof(MovementDate))]
[Index(nameof(MovementType))]
public class StockMovement
{
    [Key]
    public long StockMovementId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(30)")]
    public MovementType MovementType { get; set; }

    public int QuantityIn { get; set; }

    public int QuantityOut { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal UnitCost { get; set; }

    public int BalanceAfter { get; set; }

    public int? OpeningStockItemId { get; set; }
    public int? PurchaseItemId { get; set; }
    public int? SaleItemId { get; set; }
    public int? PurchaseReturnItemId { get; set; }
    public int? SalesReturnItemId { get; set; }

    public DateTime MovementDate { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    [ForeignKey(nameof(OpeningStockItemId))]
    public OpeningStockItem? OpeningStockItem { get; set; }

    [ForeignKey(nameof(PurchaseItemId))]
    public PurchaseItem? PurchaseItem { get; set; }

    [ForeignKey(nameof(SaleItemId))]
    public SaleItem? SaleItem { get; set; }

    [ForeignKey(nameof(PurchaseReturnItemId))]
    public PurchaseReturnItem? PurchaseReturnItem { get; set; }

    [ForeignKey(nameof(SalesReturnItemId))]
    public SalesReturnItem? SalesReturnItem { get; set; }

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;
}
