using Microsoft.EntityFrameworkCore;
using StoreManagement.DTOs.Reports;
using StoreManagement.Enums;
using StoreManagement.Repository;

namespace StoreManagement.Services.Reports;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<StockReportDto> GetStockReportAsync(bool lowStockOnly, int? categoryId, CancellationToken ct = default)
    {
        var query = _unitOfWork.Products.Query().Where(p => p.IsActive);

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (lowStockOnly)
            query = query.Where(p => p.CurrentStock <= p.MinimumStockLevel);

        var items = await query
            .OrderBy(p => p.CurrentStock - p.MinimumStockLevel)
            .ThenBy(p => p.Name)
            .Select(p => new StockReportItemDto
            {
                ProductId = p.ProductId,
                ProductName = p.Name,
                SKU = p.SKU,
                CategoryName = p.Category.Name,
                CurrentStock = p.CurrentStock,
                MinimumStockLevel = p.MinimumStockLevel,
                IsLowStock = p.CurrentStock <= p.MinimumStockLevel,
                SellingPrice = p.SellingPrice,
                AverageCost = p.AverageCost,
                StockValue = decimal.Round(p.CurrentStock * p.AverageCost, 2, MidpointRounding.AwayFromZero)
            })
            .ToListAsync(ct);

        return new StockReportDto
        {
            TotalProducts = items.Count,
            TotalUnits = items.Sum(i => i.CurrentStock),
            TotalInventoryValue = decimal.Round(items.Sum(i => i.StockValue), 2, MidpointRounding.AwayFromZero),
            LowStockCount = items.Count(i => i.IsLowStock),
            Items = items
        };
    }

    public async Task<SalesSummaryReportDto> GetSalesSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
    {
        var salesQuery = _unitOfWork.Sales.Query();
        var returnsQuery = _unitOfWork.SalesReturns.Query();

        if (fromDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SaleDate >= fromDate.Value);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SaleDate <= toDate.Value);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate <= toDate.Value);
        }

        var confirmedCount = await salesQuery.CountAsync(s => s.Status == DocumentStatus.Confirmed, ct);
        var cancelledCount = await salesQuery.CountAsync(s => s.Status == DocumentStatus.Cancelled, ct);

        var grossRevenue = await salesQuery
            .Where(s => s.Status == DocumentStatus.Confirmed)
            .SumAsync(s => (decimal?)s.Total, ct) ?? 0m;

        var totalCogs = await _unitOfWork.SaleItems.Query()
            .Where(i => i.Sale.Status == DocumentStatus.Confirmed &&
                        (!fromDate.HasValue || i.Sale.SaleDate >= fromDate.Value) &&
                        (!toDate.HasValue || i.Sale.SaleDate <= toDate.Value))
            .SumAsync(i => (decimal?)i.LineCOGS, ct) ?? 0m;

        var returnsTotal = await returnsQuery
            .Where(r => r.Status == DocumentStatus.Confirmed)
            .SumAsync(r => (decimal?)r.Total, ct) ?? 0m;

        var netRevenue = decimal.Round(grossRevenue - returnsTotal, 2, MidpointRounding.AwayFromZero);

        return new SalesSummaryReportDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            ConfirmedInvoicesCount = confirmedCount,
            CancelledInvoicesCount = cancelledCount,
            GrossSalesRevenue = decimal.Round(grossRevenue, 2, MidpointRounding.AwayFromZero),
            TotalCOGS = decimal.Round(totalCogs, 2, MidpointRounding.AwayFromZero),
            SalesReturnsTotal = decimal.Round(returnsTotal, 2, MidpointRounding.AwayFromZero),
            NetSalesRevenue = netRevenue,
            EstimatedGrossProfit = decimal.Round(netRevenue - totalCogs, 2, MidpointRounding.AwayFromZero)
        };
    }

    public async Task<PurchaseSummaryReportDto> GetPurchaseSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
    {
        var purchasesQuery = _unitOfWork.Purchases.Query();
        var returnsQuery = _unitOfWork.PurchaseReturns.Query();

        if (fromDate.HasValue)
        {
            purchasesQuery = purchasesQuery.Where(p => p.PurchaseDate >= fromDate.Value);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            purchasesQuery = purchasesQuery.Where(p => p.PurchaseDate <= toDate.Value);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate <= toDate.Value);
        }

        var confirmedCount = await purchasesQuery.CountAsync(p => p.Status == DocumentStatus.Confirmed, ct);
        var cancelledCount = await purchasesQuery.CountAsync(p => p.Status == DocumentStatus.Cancelled, ct);

        var grossPurchases = await purchasesQuery
            .Where(p => p.Status == DocumentStatus.Confirmed)
            .SumAsync(p => (decimal?)p.Total, ct) ?? 0m;

        var returnsTotal = await returnsQuery
            .Where(r => r.Status == DocumentStatus.Confirmed)
            .SumAsync(r => (decimal?)r.Total, ct) ?? 0m;

        return new PurchaseSummaryReportDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            ConfirmedInvoicesCount = confirmedCount,
            CancelledInvoicesCount = cancelledCount,
            GrossPurchasesTotal = decimal.Round(grossPurchases, 2, MidpointRounding.AwayFromZero),
            PurchaseReturnsTotal = decimal.Round(returnsTotal, 2, MidpointRounding.AwayFromZero),
            NetPurchasesTotal = decimal.Round(grossPurchases - returnsTotal, 2, MidpointRounding.AwayFromZero)
        };
    }
}
