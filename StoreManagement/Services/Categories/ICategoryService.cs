using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Categories;

namespace StoreManagement.Services.Categories;

public interface ICategoryService
{
    Task<PagedResult<CategoryDto>> GetPagedAsync(
        string? search,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CreateCategoryRequestDto request, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequestDto request, CancellationToken ct = default);
    Task<CategoryDto> SetActiveAsync(int id, bool isActive, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
