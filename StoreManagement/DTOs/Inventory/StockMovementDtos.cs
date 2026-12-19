namespace StoreManagement.DTOs.Inventory;

public class StockMovementDto
{
    public long StockMovementId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public int QuantityIn { get; set; }
    public int QuantityOut { get; set; }
    public decimal UnitCost { get; set; }
    public int BalanceAfter { get; set; }
    public DateTime MovementDate { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public int SourceItemId { get; set; }
}
