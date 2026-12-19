using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Common.Helpers;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Returns;
using StoreManagement.Enums;
using StoreManagement.Models;
using StoreManagement.Repository;
using StoreManagement.Services.Inventory;

namespace StoreManagement.Services.Returns;

public class SalesReturnService : ISalesReturnService
{
    private readonly IUnitOfWork _unitOfWork;

    public SalesReturnService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<SalesReturnDto>> GetPagedAsync(int? saleId, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var (page, size) = PagedResult<SalesReturnDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.SalesReturns.Query();
        if (saleId.HasValue)
            query = query.Where(r => r.SaleId == saleId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await Project(query)
            .OrderByDescending(r => r.SalesReturnId)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return new PagedResult<SalesReturnDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<SalesReturnDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var doc = await Project(_unitOfWork.SalesReturns.Query().Where(r => r.SalesReturnId == id))
            .FirstOrDefaultAsync(ct);

        return doc ?? throw new KeyNotFoundException($"Sales return with ID {id} was not found.");
    }

    public async Task<SalesReturnDto> CreateAsync(CreateSalesReturnRequestDto request, string userId, CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            throw new ArgumentException("At least one return item is required.");

        if (request.Items.Select(i => i.SaleItemId).Distinct().Count() != request.Items.Count)
            throw new ArgumentException("Duplicate sale item lines are not allowed in the same return.");

        var returnDate = request.ReturnDate ?? DateTime.UtcNow;
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            await DocumentNumberGenerator.AcquireResourceLockAsync(_unitOfWork, $"StoreManagement_SaleReturn_{request.SaleId}", ct);

            var sale = await _unitOfWork.Sales.Query()
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.SaleId == request.SaleId, ct)
                ?? throw new KeyNotFoundException($"Sale invoice with ID {request.SaleId} was not found.");

            if (sale.Status != DocumentStatus.Confirmed)
                throw new ConflictException($"Cannot return items against cancelled sale '{sale.InvoiceNumber}'.");

            var saleItemIds = sale.Items.Select(i => i.SaleItemId).ToList();
            var alreadyReturnedByItem = await _unitOfWork.SalesReturnItems.Query()
                .Where(ri => saleItemIds.Contains(ri.SaleItemId))
                .GroupBy(ri => ri.SaleItemId)
                .Select(g => new { SaleItemId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.SaleItemId, x => x.Qty, ct);

            var returnNumber = await DocumentNumberGenerator.NextNumberAsync(
                _unitOfWork,
                "SRT",
                returnDate,
                _unitOfWork.SalesReturns.Query().Select(r => r.ReturnNumber),
                ct);

            var salesReturn = new SalesReturn
            {
                ReturnNumber = returnNumber,
                SaleId = sale.SaleId,
                ReturnDate = returnDate,
                Status = DocumentStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedByUserId = userId,
                CreatedAt = now
            };

            decimal total = 0m;
            var pendingMovements = new List<(SalesReturnItem Item, int BalanceAfter, decimal UnitCost)>();

            foreach (var reqLine in request.Items)
            {
                var origItem = sale.Items.FirstOrDefault(i => i.SaleItemId == reqLine.SaleItemId)
                    ?? throw new ArgumentException($"SaleItem {reqLine.SaleItemId} does not belong to sale '{sale.InvoiceNumber}'.");

                var returnedBefore = alreadyReturnedByItem.GetValueOrDefault(origItem.SaleItemId, 0);
                var remaining = origItem.Quantity - returnedBefore;
                if (reqLine.Quantity > remaining)
                {
                    throw new InvalidOperationException(
                        $"Return quantity ({reqLine.Quantity}) exceeds remaining returnable quantity ({remaining}) for SaleItem {origItem.SaleItemId}.");
                }

                var balanceAfter = await StockLedgerHelper.IncrementStockOnlyAsync(
                    _unitOfWork,
                    origItem.ProductId,
                    reqLine.Quantity,
                    ct);

                var lineTotal = decimal.Round(reqLine.Quantity * origItem.UnitSellingPrice, 2, MidpointRounding.AwayFromZero);
                total += lineTotal;

                var returnItem = new SalesReturnItem
                {
                    SaleItemId = origItem.SaleItemId,
                    ProductId = origItem.ProductId,
                    Quantity = reqLine.Quantity,
                    UnitSellingPrice = origItem.UnitSellingPrice,
                    LineTotal = lineTotal
                };

                salesReturn.Items.Add(returnItem);
                pendingMovements.Add((returnItem, balanceAfter, origItem.UnitCostAtSale));
            }

            salesReturn.Total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);

            await _unitOfWork.SalesReturns.AddAsync(salesReturn, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var (item, balanceAfter, unitCost) in pendingMovements)
            {
                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.SalesReturn,
                    QuantityIn = item.Quantity,
                    QuantityOut = 0,
                    UnitCost = unitCost,
                    BalanceAfter = balanceAfter,
                    SalesReturnItemId = item.SalesReturnItemId,
                    MovementDate = returnDate,
                    CreatedByUserId = userId
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(salesReturn.SalesReturnId, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private static IQueryable<SalesReturnDto> Project(IQueryable<SalesReturn> query)
        => query.Select(r => new SalesReturnDto
        {
            SalesReturnId = r.SalesReturnId,
            ReturnNumber = r.ReturnNumber,
            SaleId = r.SaleId,
            SaleInvoiceNumber = r.Sale.InvoiceNumber,
            ReturnDate = r.ReturnDate,
            Total = r.Total,
            Status = r.Status.ToString(),
            Notes = r.Notes,
            CreatedByUserId = r.CreatedByUserId,
            CreatedByUserName = r.CreatedByUser.UserName ?? string.Empty,
            CreatedAt = r.CreatedAt,
            Items = r.Items.Select(i => new SalesReturnItemDto
            {
                SalesReturnItemId = i.SalesReturnItemId,
                SaleItemId = i.SaleItemId,
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                Quantity = i.Quantity,
                UnitSellingPrice = i.UnitSellingPrice,
                LineTotal = i.LineTotal
            }).ToList()
        });
}
