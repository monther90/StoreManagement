using System.ComponentModel.DataAnnotations;

namespace StoreManagement.DTOs.Returns;

public class CreateSalesReturnItemDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SaleItemId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class CreateSalesReturnRequestDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SaleId { get; set; }

    public DateTime? ReturnDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateSalesReturnItemDto> Items { get; set; } = [];
}

public class SalesReturnItemDto
{
    public int SalesReturnItemId { get; set; }
    public int SaleItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitSellingPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class SalesReturnDto
{
    public int SalesReturnId { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public int SaleId { get; set; }
    public string SaleInvoiceNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<SalesReturnItemDto> Items { get; set; } = [];
}

public class CreatePurchaseReturnItemDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int PurchaseItemId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class CreatePurchaseReturnRequestDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int PurchaseId { get; set; }

    public DateTime? ReturnDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreatePurchaseReturnItemDto> Items { get; set; } = [];
}

public class PurchaseReturnItemDto
{
    public int PurchaseReturnItemId { get; set; }
    public int PurchaseItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
}

public class PurchaseReturnDto
{
    public int PurchaseReturnId { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public int PurchaseId { get; set; }
    public string PurchaseInvoiceNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<PurchaseReturnItemDto> Items { get; set; } = [];
}
