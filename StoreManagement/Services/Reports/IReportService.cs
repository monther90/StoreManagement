using StoreManagement.DTOs.Reports;

namespace StoreManagement.Services.Reports;

public interface IReportService
{
    Task<StockReportDto> GetStockReportAsync(bool lowStockOnly, int? categoryId, CancellationToken ct = default);
    Task<SalesSummaryReportDto> GetSalesSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    Task<PurchaseSummaryReportDto> GetPurchaseSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
}
