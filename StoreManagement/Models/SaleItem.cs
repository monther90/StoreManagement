using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreManagement.Models;

/// <summary>
/// Line item belonging to a <see cref="Sale"/> invoice, storing selling price and COGS snapshots.
/// </summary>
public class SaleItem
{
    [Key]
    public int SaleItemId { get; set; }

    [Required]
    public int SaleId { get; set; }

    [Required]
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitSellingPrice { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal UnitCostAtSale { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineCOGS { get; set; }

    [ForeignKey(nameof(SaleId))]
    public Sale Sale { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public ICollection<SalesReturnItem> SalesReturnItems { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
