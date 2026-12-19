using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Sales;

namespace StoreManagement.Services.Sales;

public interface ISaleService
{
    Task<PagedResult<SaleDto>> GetPagedAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<SaleDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SaleDto> CreateAsync(CreateSaleRequestDto request, string userId, CancellationToken ct = default);
    Task<SaleDto> CancelAsync(int id, string adminUserId, CancellationToken ct = default);
}
