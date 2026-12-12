using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreManagement.Models;

/// <summary>
/// Line item belonging to an <see cref="OpeningStock"/> document.
/// </summary>
public class OpeningStockItem
{
    [Key]
    public int OpeningStockItemId { get; set; }

    [Required]
    public int OpeningStockId { get; set; }

    [Required]
    public int ProductId { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal UnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [ForeignKey(nameof(OpeningStockId))]
    public OpeningStock OpeningStock { get; set; } = null!;

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
