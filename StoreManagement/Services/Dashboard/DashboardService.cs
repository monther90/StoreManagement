using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreManagement.DTOs.Dashboard;
using StoreManagement.Models;
using StoreManagement.Repository;

namespace StoreManagement.Services.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardService(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var nowOffset = DateTimeOffset.UtcNow;

        var users = await _userManager.Users
            .AsNoTracking()
            .Select(u => new
            {
                u.IsActive,
                u.EmailConfirmed,
                u.LockoutEnabled,
                u.LockoutEnd
            })
            .ToListAsync(ct);

        var userStats = new UserStatsDto
        {
            TotalUsers = users.Count,
            ActiveUsers = users.Count(u => u.IsActive && !(u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd.Value > nowOffset)),
            LockedUsers = users.Count(u => u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd.Value > nowOffset),
            UnconfirmedUsers = users.Count(u => !u.EmailConfirmed)
        };

        var products = await _unitOfWork.Products.Query()
            .Select(p => new
            {
                p.ProductId,
                p.Name,
                p.SKU,
                p.CategoryId,
                CategoryName = p.Category.Name,
                p.CurrentStock,
                p.MinimumStockLevel,
                p.AverageCost,
                p.SellingPrice,
                p.IsActive
            })
            .ToListAsync(ct);

        var activeProducts = products.Where(p => p.IsActive).ToList();
        var lowStockProducts = activeProducts
            .Where(p => p.CurrentStock <= p.MinimumStockLevel)
            .OrderByDescending(p => p.MinimumStockLevel - p.CurrentStock)
            .ThenBy(p => p.CurrentStock)
            .ThenBy(p => p.Name)
            .ToList();

        var entityCounts = new EntityCountsDto
        {
            Categories = await _unitOfWork.Categories.CountAsync(ct: ct),
            Products = products.Count,
            ActiveProducts = activeProducts.Count,
            LowStockProducts = lowStockProducts.Count,
            OutOfStockProducts = activeProducts.Count(p => p.CurrentStock == 0),
            OpeningStocks = await _unitOfWork.OpeningStocks.CountAsync(ct: ct),
            Purchases = await _unitOfWork.Purchases.CountAsync(ct: ct),
            Sales = await _unitOfWork.Sales.CountAsync(ct: ct),
            PurchaseReturns = await _unitOfWork.PurchaseReturns.CountAsync(ct: ct),
            SalesReturns = await _unitOfWork.SalesReturns.CountAsync(ct: ct),
            StockMovements = await _unitOfWork.StockMovements.CountAsync(ct: ct)
        };

        var totalStockUnits = activeProducts.Sum(p => p.CurrentStock);
        var totalInventoryValue = decimal.Round(
            activeProducts.Sum(p => p.CurrentStock * p.AverageCost),
            2,
            MidpointRounding.AwayFromZero);

        var lowStockComparison = lowStockProducts
            .Take(10)
            .Select(p => new ProductStockLevelChartDto
            {
                ProductId = p.ProductId,
                ProductName = p.Name,
                SKU = p.SKU,
                CurrentStock = p.CurrentStock,
                MinimumStockLevel = p.MinimumStockLevel,
                Deficit = Math.Max(0, p.MinimumStockLevel - p.CurrentStock)
            })
            .ToList();

        var topStockLevels = activeProducts
            .OrderByDescending(p => p.CurrentStock)
            .ThenBy(p => p.Name)
            .Take(10)
            .Select(p => new ProductStockLevelChartDto
            {
                ProductId = p.ProductId,
                ProductName = p.Name,
                SKU = p.SKU,
                CurrentStock = p.CurrentStock,
                MinimumStockLevel = p.MinimumStockLevel,
                Deficit = Math.Max(0, p.MinimumStockLevel - p.CurrentStock)
            })
            .ToList();

        var stockByCategory = activeProducts
            .GroupBy(p => new { p.CategoryId, p.CategoryName })
            .Select(g => new CategoryStockChartDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                ProductsCount = g.Count(),
                TotalStockQuantity = g.Sum(x => x.CurrentStock),
                LowStockCount = g.Count(x => x.CurrentStock <= x.MinimumStockLevel)
            })
            .OrderByDescending(c => c.TotalStockQuantity)
            .ThenBy(c => c.CategoryName)
            .ToList();

        var lowStockAlerts = lowStockProducts
            .Select(p => new LowStockAlertDto
            {
                ProductId = p.ProductId,
                ProductName = p.Name,
                SKU = p.SKU,
                CategoryName = p.CategoryName,
                CurrentStock = p.CurrentStock,
                MinimumStockLevel = p.MinimumStockLevel,
                Deficit = Math.Max(0, p.MinimumStockLevel - p.CurrentStock),
                AverageCost = p.AverageCost,
                SellingPrice = p.SellingPrice
            })
            .ToList();

        return new DashboardSummaryDto
        {
            Users = userStats,
            EntityCounts = entityCounts,
            TotalStockUnits = totalStockUnits,
            TotalInventoryValue = totalInventoryValue,
            LowStockComparisonChart = lowStockComparison,
            TopStockLevelsChart = topStockLevels,
            StockByCategoryChart = stockByCategory,
            LowStockAlerts = lowStockAlerts
        };
    }
}
