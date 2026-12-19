using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.OpeningStocks;

public class CreateOpeningStockItemDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    [Range(0, 999999999.9999)]
    public decimal UnitCost { get; set; }
}

public class CreateOpeningStockRequestDto
{
    public DateTime? OpeningDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateOpeningStockItemDto> Items { get; set; } = [];
}

public class OpeningStockItemDto
{
    public int OpeningStockItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
}

public class OpeningStockDto
{
    public int OpeningStockId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public DateTime OpeningDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public decimal TotalValue { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<OpeningStockItemDto> Items { get; set; } = [];
}
