using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Products;

namespace StoreManagement.Services.Products;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(
        string? search,
        int? categoryId,
        bool? isActive,
        bool lowStockOnly,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProductDto> CreateAsync(CreateProductRequestDto request, CancellationToken ct = default);
    Task<ProductDto> UpdateAsync(int id, UpdateProductRequestDto request, CancellationToken ct = default);
    Task<ProductDto> SetActiveAsync(int id, bool isActive, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
