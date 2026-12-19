using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Returns;

namespace StoreManagement.Services.Returns;

public interface ISalesReturnService
{
    Task<PagedResult<SalesReturnDto>> GetPagedAsync(int? saleId, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<SalesReturnDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SalesReturnDto> CreateAsync(CreateSalesReturnRequestDto request, string userId, CancellationToken ct = default);
}

public interface IPurchaseReturnService
{
    Task<PagedResult<PurchaseReturnDto>> GetPagedAsync(int? purchaseId, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<PurchaseReturnDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnRequestDto request, string userId, CancellationToken ct = default);
}
