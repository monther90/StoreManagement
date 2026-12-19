using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoreManagement.Common.Exceptions;
using StoreManagement.DTOs.Categories;
using StoreManagement.DTOs.OpeningStocks;
using StoreManagement.DTOs.Products;
using StoreManagement.DTOs.Purchases;
using StoreManagement.DTOs.Returns;
using StoreManagement.DTOs.Sales;
using StoreManagement.Enums;
using StoreManagement.Models;
using StoreManagement.Services.Categories;
using StoreManagement.Services.Dashboard;
using StoreManagement.Services.OpeningStocks;
using StoreManagement.Services.Products;
using StoreManagement.Services.Purchases;
using StoreManagement.Services.Reports;
using StoreManagement.Services.Returns;
using StoreManagement.Services.Sales;
using Xunit;

namespace StoreManagement.Tests;

public class InventoryWorkflowTests
{
    [Fact]
    public async Task OpeningStock_PurchaseMWA_SaleCOGS_Returns_And_Cancellation_WorkAtomically()
    {
        await using var scope = await SqliteTestScope.CreateAsync();
        var uow = scope.UnitOfWork;

        var catService = new CategoryService(uow);
        var prodService = new ProductService(uow);
        var openingService = new OpeningStockService(uow);
        var purchaseService = new PurchaseService(uow);
        var saleService = new SaleService(uow);
        var salesReturnService = new SalesReturnService(uow);
        var purchaseReturnService = new PurchaseReturnService(uow);
        var reportService = new ReportService(uow);

        // 1. Category & Product + duplicate SKU guard
        var cat = await catService.CreateAsync(new CreateCategoryRequestDto { Name = "Electronics" });
        var prod = await prodService.CreateAsync(new CreateProductRequestDto
        {
            CategoryId = cat.CategoryId,
            Name = "USB-C Cable",
            SKU = "SKU-001",
            SellingPrice = 25.00m,
            MinimumStockLevel = 8
        });

        await Assert.ThrowsAsync<ConflictException>(() => prodService.CreateAsync(new CreateProductRequestDto
        {
            CategoryId = cat.CategoryId,
            Name = "Duplicate",
            SKU = "sku-001",
            SellingPrice = 10m,
            MinimumStockLevel = 1
        }));

        // 2. Opening Stock: 10 @ 10.00 -> Stock=10, Avg=10.0000
        var opn = await openingService.CreateAsync(new CreateOpeningStockRequestDto
        {
            Items = [new CreateOpeningStockItemDto { ProductId = prod.ProductId, Quantity = 10, UnitCost = 10.00m }]
        }, scope.AdminUserId);

        Assert.StartsWith("OPN-", opn.ReferenceNumber);
        var afterOpn = await prodService.GetByIdAsync(prod.ProductId);
        Assert.Equal(10, afterOpn.CurrentStock);
        Assert.Equal(10.0000m, afterOpn.AverageCost);

        // 3. Purchase: 10 @ 14.00 -> Stock=20, Avg=(100+140)/20=12.0000
        var pur = await purchaseService.CreateAsync(new CreatePurchaseRequestDto
        {
            SupplierName = "Tech Supply",
            Items = [new CreatePurchaseItemDto { ProductId = prod.ProductId, Quantity = 10, UnitCost = 14.00m }]
        }, scope.AdminUserId);

        Assert.StartsWith("PUR-", pur.InvoiceNumber);
        var afterPur = await prodService.GetByIdAsync(prod.ProductId);
        Assert.Equal(20, afterPur.CurrentStock);
        Assert.Equal(12.0000m, afterPur.AverageCost);

        // 4. Oversell rejected -> Stock remains 20
        await Assert.ThrowsAsync<InvalidOperationException>(() => saleService.CreateAsync(new CreateSaleRequestDto
        {
            CustomerName = "Oversell",
            Items = [new CreateSaleItemDto { ProductId = prod.ProductId, Quantity = 25 }]
        }, scope.AdminUserId));

        Assert.Equal(20, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        // 5. Sale: 5 units -> Total=125.00, LineCOGS=60.00, Stock=15, Avg remains 12.0000
        var sale = await saleService.CreateAsync(new CreateSaleRequestDto
        {
            CustomerName = "Ahmed",
            Items = [new CreateSaleItemDto { ProductId = prod.ProductId, Quantity = 5 }]
        }, scope.AdminUserId);

        Assert.StartsWith("SAL-", sale.InvoiceNumber);
        Assert.Equal(125.00m, sale.Total);
        Assert.Equal(12.0000m, sale.Items[0].UnitCostAtSale);
        Assert.Equal(60.00m, sale.Items[0].LineCOGS);
        Assert.Equal(15, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        // 6. Sales Return: return 2 of 5 -> Stock=17; returning 4 more exceeds remaining 3 -> throws
        var srt = await salesReturnService.CreateAsync(new CreateSalesReturnRequestDto
        {
            SaleId = sale.SaleId,
            Items = [new CreateSalesReturnItemDto { SaleItemId = sale.Items[0].SaleItemId, Quantity = 2 }]
        }, scope.AdminUserId);

        Assert.StartsWith("SRT-", srt.ReturnNumber);
        Assert.Equal(50.00m, srt.Total);
        Assert.Equal(17, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => salesReturnService.CreateAsync(new CreateSalesReturnRequestDto
        {
            SaleId = sale.SaleId,
            Items = [new CreateSalesReturnItemDto { SaleItemId = sale.Items[0].SaleItemId, Quantity = 4 }]
        }, scope.AdminUserId));

        // 7. Purchase Return: return 5 of 10 -> Stock=12; returning 6 more exceeds remaining 5 -> throws
        var prt = await purchaseReturnService.CreateAsync(new CreatePurchaseReturnRequestDto
        {
            PurchaseId = pur.PurchaseId,
            Items = [new CreatePurchaseReturnItemDto { PurchaseItemId = pur.Items[0].PurchaseItemId, Quantity = 5 }]
        }, scope.AdminUserId);

        Assert.StartsWith("PRT-", prt.ReturnNumber);
        Assert.Equal(12, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => purchaseReturnService.CreateAsync(new CreatePurchaseReturnRequestDto
        {
            PurchaseId = pur.PurchaseId,
            Items = [new CreatePurchaseReturnItemDto { PurchaseItemId = pur.Items[0].PurchaseItemId, Quantity = 6 }]
        }, scope.AdminUserId));

        // 8. Cannot cancel sale/purchase once returns exist
        await Assert.ThrowsAsync<ConflictException>(() => saleService.CancelAsync(sale.SaleId, scope.AdminUserId));
        await Assert.ThrowsAsync<ConflictException>(() => purchaseService.CancelAsync(pur.PurchaseId, scope.AdminUserId));

        // 9. Second sale without returns can be cancelled cleanly and records CancellationReversal
        var sale2 = await saleService.CreateAsync(new CreateSaleRequestDto
        {
            Items = [new CreateSaleItemDto { ProductId = prod.ProductId, Quantity = 4 }]
        }, scope.AdminUserId);
        Assert.Equal(8, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        var cancelled = await saleService.CancelAsync(sale2.SaleId, scope.AdminUserId);
        Assert.Equal(DocumentStatus.Cancelled.ToString(), cancelled.Status);
        Assert.Equal(12, (await prodService.GetByIdAsync(prod.ProductId)).CurrentStock);

        var reversalCount = await scope.DbContext.StockMovements
            .CountAsync(m => m.MovementType == MovementType.CancellationReversal);
        Assert.Equal(1, reversalCount);

        // 10. Reports match final figures
        var stockReport = await reportService.GetStockReportAsync(lowStockOnly: false, categoryId: null);
        Assert.Equal(1, stockReport.TotalProducts);
        Assert.Equal(12, stockReport.TotalUnits);
    }

    [Fact]
    public async Task DashboardSummary_ReturnsUserCounts_EntityCounts_And_LowStockCharts()
    {
        await using var scope = await SqliteTestScope.CreateAsync();
        var uow = scope.UnitOfWork;

        var catService = new CategoryService(uow);
        var prodService = new ProductService(uow);
        var openingService = new OpeningStockService(uow);

        var cat = await catService.CreateAsync(new CreateCategoryRequestDto { Name = "Snacks" });
        var lowProd = await prodService.CreateAsync(new CreateProductRequestDto
        {
            CategoryId = cat.CategoryId,
            Name = "Chips",
            SKU = "SNK-1",
            SellingPrice = 10m,
            MinimumStockLevel = 20
        });
        var healthyProd = await prodService.CreateAsync(new CreateProductRequestDto
        {
            CategoryId = cat.CategoryId,
            Name = "Juice",
            SKU = "SNK-2",
            SellingPrice = 15m,
            MinimumStockLevel = 5
        });

        await openingService.CreateAsync(new CreateOpeningStockRequestDto
        {
            Items =
            [
                new CreateOpeningStockItemDto { ProductId = lowProd.ProductId, Quantity = 6, UnitCost = 5m },
                new CreateOpeningStockItemDto { ProductId = healthyProd.ProductId, Quantity = 30, UnitCost = 8m }
            ]
        }, scope.AdminUserId);

        using var userManager = new UserManager<ApplicationUser>(
            new UserStore<ApplicationUser>(scope.DbContext),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            services: null!,
            LoggerFactory.Create(_ => { }).CreateLogger<UserManager<ApplicationUser>>());

        var dashboardService = new DashboardService(uow, userManager);
        var summary = await dashboardService.GetSummaryAsync();

        Assert.Equal(1, summary.Users.TotalUsers);
        Assert.Equal(1, summary.EntityCounts.Categories);
        Assert.Equal(2, summary.EntityCounts.Products);
        Assert.Equal(1, summary.EntityCounts.LowStockProducts);
        Assert.Equal(1, summary.EntityCounts.OpeningStocks);
        Assert.Equal(2, summary.EntityCounts.StockMovements);
        Assert.Equal(36, summary.TotalStockUnits);
        Assert.Equal(270.00m, summary.TotalInventoryValue);
        Assert.Single(summary.LowStockAlerts);
        Assert.Equal("Chips", summary.LowStockAlerts[0].ProductName);
        Assert.Equal(14, summary.LowStockAlerts[0].Deficit);
        Assert.Single(summary.LowStockComparisonChart);
        Assert.Equal(2, summary.TopStockLevelsChart.Count);
        Assert.Single(summary.StockByCategoryChart);
    }
}
