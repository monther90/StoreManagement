using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreManagement.Models;

/// <summary>
/// Line item returned by customer against an original <see cref="SaleItem"/>.
/// </summary>
public class SalesReturnItem
{
    [Key]
    public int SalesReturnItemId { get; set; }

    [Required]
    public int SalesReturnId { get; set; }

    [Required]
    public int SaleItemId { get; set; }

    [Required]
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitSellingPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [ForeignKey(nameof(SalesReturnId))]
    public SalesReturn SalesReturn { get; set; } = null!;

    [ForeignKey(nameof(SaleItemId))]
    public SaleItem SaleItem { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
