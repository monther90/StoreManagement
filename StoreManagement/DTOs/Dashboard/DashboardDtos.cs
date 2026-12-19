namespace StoreManagement.DTOs.Dashboard;

public class UserStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int LockedUsers { get; set; }
    public int UnconfirmedUsers { get; set; }
}

public class EntityCountsDto
{
    public int Categories { get; set; }
    public int Products { get; set; }
    public int ActiveProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int OutOfStockProducts { get; set; }
    public int OpeningStocks { get; set; }
    public int Purchases { get; set; }
    public int Sales { get; set; }
    public int PurchaseReturns { get; set; }
    public int SalesReturns { get; set; }
    public int StockMovements { get; set; }
}

public class CategoryStockChartDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int ProductsCount { get; set; }
    public int TotalStockQuantity { get; set; }
    public int LowStockCount { get; set; }
}

public class ProductStockLevelChartDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public int CurrentStock { get; set; }
    public int MinimumStockLevel { get; set; }
    public int Deficit { get; set; }
}

public class LowStockAlertDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int MinimumStockLevel { get; set; }
    public int Deficit { get; set; }
    public decimal AverageCost { get; set; }
    public decimal SellingPrice { get; set; }
}

public class DashboardSummaryDto
{
    public UserStatsDto Users { get; set; } = new();
    public EntityCountsDto EntityCounts { get; set; } = new();
    public int TotalStockUnits { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public List<ProductStockLevelChartDto> LowStockComparisonChart { get; set; } = [];
    public List<ProductStockLevelChartDto> TopStockLevelsChart { get; set; } = [];
    public List<CategoryStockChartDto> StockByCategoryChart { get; set; } = [];
    public List<LowStockAlertDto> LowStockAlerts { get; set; } = [];
}
