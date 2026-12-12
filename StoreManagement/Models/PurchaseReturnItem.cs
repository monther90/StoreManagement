using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreManagement.Models;

/// <summary>
/// Line item returned to supplier against an original <see cref="PurchaseItem"/>.
/// </summary>
public class PurchaseReturnItem
{
    [Key]
    public int PurchaseReturnItemId { get; set; }

    [Required]
    public int PurchaseReturnId { get; set; }

    [Required]
    public int PurchaseItemId { get; set; }

    [Required]
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal UnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [ForeignKey(nameof(PurchaseReturnId))]
    public PurchaseReturn PurchaseReturn { get; set; } = null!;

    [ForeignKey(nameof(PurchaseItemId))]
    public PurchaseItem PurchaseItem { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
