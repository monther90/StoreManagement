using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.Sales;

public class CreateSaleItemDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class CreateSaleRequestDto
{
    [MaxLength(150)]
    public string? CustomerName { get; set; }

    public DateTime? SaleDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateSaleItemDto> Items { get; set; } = [];
}

public class SaleItemDto
{
    public int SaleItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public int Quantity { get; set; }
    public decimal UnitSellingPrice { get; set; }
    public decimal UnitCostAtSale { get; set; }
    public decimal LineTotal { get; set; }
    public decimal LineCOGS { get; set; }
}

public class SaleDto
{
    public int SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancelledByUserName { get; set; }
    public DateTime? CancelledAt { get; set; }
    public List<SaleItemDto> Items { get; set; } = [];
}
