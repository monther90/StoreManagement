using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Purchases;

namespace StoreManagement.Services.Purchases;

public interface IPurchaseService
{
    Task<PagedResult<PurchaseDto>> GetPagedAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    Task<PurchaseDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PurchaseDto> CreateAsync(CreatePurchaseRequestDto request, string userId, CancellationToken ct = default);
    Task<PurchaseDto> CancelAsync(int id, string adminUserId, CancellationToken ct = default);
}
