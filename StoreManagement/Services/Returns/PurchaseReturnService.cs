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

public class PurchaseReturnService : IPurchaseReturnService
{
    private readonly IUnitOfWork _unitOfWork;

    public PurchaseReturnService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PurchaseReturnDto>> GetPagedAsync(int? purchaseId, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var (page, size) = PagedResult<PurchaseReturnDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.PurchaseReturns.Query();
        if (purchaseId.HasValue)
            query = query.Where(r => r.PurchaseId == purchaseId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await Project(query)
            .OrderByDescending(r => r.PurchaseReturnId)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return new PagedResult<PurchaseReturnDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<PurchaseReturnDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var doc = await Project(_unitOfWork.PurchaseReturns.Query().Where(r => r.PurchaseReturnId == id))
            .FirstOrDefaultAsync(ct);

        return doc ?? throw new KeyNotFoundException($"Purchase return with ID {id} was not found.");
    }

    public async Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnRequestDto request, string userId, CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            throw new ArgumentException("At least one return item is required.");

        if (request.Items.Select(i => i.PurchaseItemId).Distinct().Count() != request.Items.Count)
            throw new ArgumentException("Duplicate purchase item lines are not allowed in the same return.");

        var returnDate = request.ReturnDate ?? DateTime.UtcNow;
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            await DocumentNumberGenerator.AcquireResourceLockAsync(_unitOfWork, $"StoreManagement_PurchaseReturn_{request.PurchaseId}", ct);

            var purchase = await _unitOfWork.Purchases.Query()
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.PurchaseId == request.PurchaseId, ct)
                ?? throw new KeyNotFoundException($"Purchase invoice with ID {request.PurchaseId} was not found.");

            if (purchase.Status != DocumentStatus.Confirmed)
                throw new ConflictException($"Cannot return items against cancelled purchase '{purchase.InvoiceNumber}'.");

            var purchaseItemIds = purchase.Items.Select(i => i.PurchaseItemId).ToList();
            var alreadyReturnedByItem = await _unitOfWork.PurchaseReturnItems.Query()
                .Where(ri => purchaseItemIds.Contains(ri.PurchaseItemId))
                .GroupBy(ri => ri.PurchaseItemId)
                .Select(g => new { PurchaseItemId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.PurchaseItemId, x => x.Qty, ct);

            var returnNumber = await DocumentNumberGenerator.NextNumberAsync(
                _unitOfWork,
                "PRT",
                returnDate,
                _unitOfWork.PurchaseReturns.Query().Select(r => r.ReturnNumber),
                ct);

            var purchaseReturn = new PurchaseReturn
            {
                ReturnNumber = returnNumber,
                PurchaseId = purchase.PurchaseId,
                ReturnDate = returnDate,
                Status = DocumentStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedByUserId = userId,
                CreatedAt = now
            };

            decimal total = 0m;
            var pendingMovements = new List<(PurchaseReturnItem Item, int BalanceAfter, decimal UnitCost)>();

            foreach (var reqLine in request.Items)
            {
                var origItem = purchase.Items.FirstOrDefault(i => i.PurchaseItemId == reqLine.PurchaseItemId)
                    ?? throw new ArgumentException($"PurchaseItem {reqLine.PurchaseItemId} does not belong to purchase '{purchase.InvoiceNumber}'.");

                var returnedBefore = alreadyReturnedByItem.GetValueOrDefault(origItem.PurchaseItemId, 0);
                var remaining = origItem.Quantity - returnedBefore;
                if (reqLine.Quantity > remaining)
                {
                    throw new InvalidOperationException(
                        $"Return quantity ({reqLine.Quantity}) exceeds remaining returnable quantity ({remaining}) for PurchaseItem {origItem.PurchaseItemId}.");
                }

                var balanceAfter = await StockLedgerHelper.ReversePurchaseWithMwaAsync(
                    _unitOfWork,
                    origItem.ProductId,
                    reqLine.Quantity,
                    origItem.UnitCost,
                    "return purchase",
                    ct);

                var lineTotal = decimal.Round(reqLine.Quantity * origItem.UnitCost, 2, MidpointRounding.AwayFromZero);
                total += lineTotal;

                var returnItem = new PurchaseReturnItem
                {
                    PurchaseItemId = origItem.PurchaseItemId,
                    ProductId = origItem.ProductId,
                    Quantity = reqLine.Quantity,
                    UnitCost = origItem.UnitCost,
                    LineTotal = lineTotal
                };

                purchaseReturn.Items.Add(returnItem);
                pendingMovements.Add((returnItem, balanceAfter, origItem.UnitCost));
            }

            purchaseReturn.Total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);

            await _unitOfWork.PurchaseReturns.AddAsync(purchaseReturn, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var (item, balanceAfter, unitCost) in pendingMovements)
            {
                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.PurchaseReturn,
                    QuantityIn = 0,
                    QuantityOut = item.Quantity,
                    UnitCost = unitCost,
                    BalanceAfter = balanceAfter,
                    PurchaseReturnItemId = item.PurchaseReturnItemId,
                    MovementDate = returnDate,
                    CreatedByUserId = userId
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(purchaseReturn.PurchaseReturnId, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private static IQueryable<PurchaseReturnDto> Project(IQueryable<PurchaseReturn> query)
        => query.Select(r => new PurchaseReturnDto
        {
            PurchaseReturnId = r.PurchaseReturnId,
            ReturnNumber = r.ReturnNumber,
            PurchaseId = r.PurchaseId,
            PurchaseInvoiceNumber = r.Purchase.InvoiceNumber,
            ReturnDate = r.ReturnDate,
            Total = r.Total,
            Status = r.Status.ToString(),
            Notes = r.Notes,
            CreatedByUserId = r.CreatedByUserId,
            CreatedByUserName = r.CreatedByUser.UserName ?? string.Empty,
            CreatedAt = r.CreatedAt,
            Items = r.Items.Select(i => new PurchaseReturnItemDto
            {
                PurchaseReturnItemId = i.PurchaseReturnItemId,
                PurchaseItemId = i.PurchaseItemId,
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
                LineTotal = i.LineTotal
            }).ToList()
        });
}
