using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.Products;

public class ProductDto
{
    public int ProductId { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string? Description { get; set; }
    public decimal SellingPrice { get; set; }
    public int MinimumStockLevel { get; set; }
    public int CurrentStock { get; set; }
    public decimal AverageCost { get; set; }
    public bool IsLowStock => IsActive && CurrentStock <= MinimumStockLevel;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateProductRequestDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? SKU { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(0, 999999999.99)]
    public decimal SellingPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int MinimumStockLevel { get; set; }
}

public class UpdateProductRequestDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? SKU { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(0, 999999999.99)]
    public decimal SellingPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int MinimumStockLevel { get; set; }

    public bool IsActive { get; set; } = true;
}
