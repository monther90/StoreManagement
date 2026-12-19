namespace StoreManagement.DTOs.Reports;

public class StockReportItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int MinimumStockLevel { get; set; }
    public bool IsLowStock { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal AverageCost { get; set; }
    public decimal StockValue { get; set; }
}

public class StockReportDto
{
    public int TotalProducts { get; set; }
    public int TotalUnits { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public int LowStockCount { get; set; }
    public List<StockReportItemDto> Items { get; set; } = [];
}

public class SalesSummaryReportDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int ConfirmedInvoicesCount { get; set; }
    public int CancelledInvoicesCount { get; set; }
    public decimal GrossSalesRevenue { get; set; }
    public decimal TotalCOGS { get; set; }
    public decimal SalesReturnsTotal { get; set; }
    public decimal NetSalesRevenue { get; set; }
    public decimal EstimatedGrossProfit { get; set; }
}

public class PurchaseSummaryReportDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int ConfirmedInvoicesCount { get; set; }
    public int CancelledInvoicesCount { get; set; }
    public decimal GrossPurchasesTotal { get; set; }
    public decimal PurchaseReturnsTotal { get; set; }
    public decimal NetPurchasesTotal { get; set; }
}
