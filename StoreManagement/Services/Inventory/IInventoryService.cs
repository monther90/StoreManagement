using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Inventory;
using StoreManagement.DTOs.Products;

namespace StoreManagement.Services.Inventory;

public interface IInventoryService
{
    Task<PagedResult<ProductDto>> GetInventoryAsync(
        string? search,
        int? categoryId,
        bool lowStockOnly,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        int? productId,
        string? movementType,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
}
