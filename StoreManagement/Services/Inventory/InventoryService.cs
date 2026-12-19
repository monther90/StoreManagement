using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Inventory;
using StoreManagement.DTOs.Products;
using StoreManagement.Enums;
using StoreManagement.Repository;

namespace StoreManagement.Services.Inventory;

public class InventoryService : IInventoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public InventoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ProductDto>> GetInventoryAsync(
        string? search,
        int? categoryId,
        bool lowStockOnly,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<ProductDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.Products.Query().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Name.Contains(term) || (p.SKU != null && p.SKU.Contains(term)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (lowStockOnly)
        {
            query = query.Where(p => p.CurrentStock <= p.MinimumStockLevel);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderBy(p => p.CurrentStock - p.MinimumStockLevel)
            .ThenBy(p => p.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new ProductDto
            {
                ProductId = p.ProductId,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                Name = p.Name,
                SKU = p.SKU,
                Description = p.Description,
                SellingPrice = p.SellingPrice,
                MinimumStockLevel = p.MinimumStockLevel,
                CurrentStock = p.CurrentStock,
                AverageCost = p.AverageCost,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(ct);

        return new PagedResult<ProductDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        int? productId,
        string? movementType,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<StockMovementDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.StockMovements.Query();

        if (productId.HasValue)
        {
            query = query.Where(m => m.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            if (!Enum.TryParse<MovementType>(movementType.Trim(), ignoreCase: true, out var parsedType))
                throw new ArgumentException($"Invalid movementType '{movementType}'.");

            query = query.Where(m => m.MovementType == parsedType);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(m => m.MovementDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(m => m.MovementDate <= toDate.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(m => m.StockMovementId)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(m => new StockMovementDto
            {
                StockMovementId = m.StockMovementId,
                ProductId = m.ProductId,
                ProductName = m.Product.Name,
                SKU = m.Product.SKU,
                MovementType = m.MovementType.ToString(),
                QuantityIn = m.QuantityIn,
                QuantityOut = m.QuantityOut,
                UnitCost = m.UnitCost,
                BalanceAfter = m.BalanceAfter,
                MovementDate = m.MovementDate,
                CreatedByUserName = m.CreatedByUser.UserName ?? string.Empty,
                SourceType =
                    m.OpeningStockItemId != null ? "OpeningStockItem" :
                    m.PurchaseItemId != null ? "PurchaseItem" :
                    m.SaleItemId != null ? "SaleItem" :
                    m.PurchaseReturnItemId != null ? "PurchaseReturnItem" :
                    "SalesReturnItem",
                SourceItemId =
                    m.OpeningStockItemId ??
                    m.PurchaseItemId ??
                    m.SaleItemId ??
                    m.PurchaseReturnItemId ??
                    m.SalesReturnItemId ?? 0
            })
            .ToListAsync(ct);

        return new PagedResult<StockMovementDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }
}
