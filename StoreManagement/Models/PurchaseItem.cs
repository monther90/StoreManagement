using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreManagement.Models;

/// <summary>
/// Line item belonging to a <see cref="Purchase"/> invoice.
/// </summary>
public class PurchaseItem
{
    [Key]
    public int PurchaseItemId { get; set; }

    [Required]
    public int PurchaseId { get; set; }

    [Required]
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal UnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [ForeignKey(nameof(PurchaseId))]
    public Purchase Purchase { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public ICollection<PurchaseReturnItem> PurchaseReturnItems { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
