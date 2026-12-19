using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.OpeningStocks;

namespace StoreManagement.Services.OpeningStocks;

public interface IOpeningStockService
{
    Task<PagedResult<OpeningStockDto>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<OpeningStockDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<OpeningStockDto> CreateAsync(CreateOpeningStockRequestDto request, string userId, CancellationToken ct = default);
}
