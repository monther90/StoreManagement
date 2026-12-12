using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StoreManagement.Models;

/// <summary>
/// Store product with current integer stock balance and moving weighted average cost.
/// </summary>
[Index(nameof(CategoryId))]
public class Product
{
    [Key]
    public int ProductId { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? SKU { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal SellingPrice { get; set; }

    public int MinimumStockLevel { get; set; }

    public int CurrentStock { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal AverageCost { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    [ForeignKey(nameof(CategoryId))]
    public Category Category { get; set; } = null!;

    public ICollection<OpeningStockItem> OpeningStockItems { get; set; } = [];
    public ICollection<PurchaseItem> PurchaseItems { get; set; } = [];
    public ICollection<SaleItem> SaleItems { get; set; } = [];
    public ICollection<PurchaseReturnItem> PurchaseReturnItems { get; set; } = [];
    public ICollection<SalesReturnItem> SalesReturnItems { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
