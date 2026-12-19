using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Common.Helpers;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Purchases;
using StoreManagement.Enums;
using StoreManagement.Models;
using StoreManagement.Repository;
using StoreManagement.Services.Inventory;

namespace StoreManagement.Services.Purchases;

public class PurchaseService : IPurchaseService
{
    private readonly IUnitOfWork _unitOfWork;

    public PurchaseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PurchaseDto>> GetPagedAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<PurchaseDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.Purchases.Query();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.InvoiceNumber.Contains(term) || p.SupplierName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<DocumentStatus>(status.Trim(), ignoreCase: true, out var parsedStatus))
                throw new ArgumentException($"Invalid status '{status}'.");

            query = query.Where(p => p.Status == parsedStatus);
        }

        if (fromDate.HasValue)
            query = query.Where(p => p.PurchaseDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(p => p.PurchaseDate <= toDate.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await ProjectPurchases(query)
            .OrderByDescending(p => p.PurchaseId)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return new PagedResult<PurchaseDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<PurchaseDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var purchase = await ProjectPurchases(_unitOfWork.Purchases.Query().Where(p => p.PurchaseId == id))
            .FirstOrDefaultAsync(ct);

        return purchase ?? throw new KeyNotFoundException($"Purchase invoice with ID {id} was not found.");
    }

    public async Task<PurchaseDto> CreateAsync(CreatePurchaseRequestDto request, string userId, CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            throw new ArgumentException("At least one purchase item is required.");

        if (request.Items.Select(i => i.ProductId).Distinct().Count() != request.Items.Count)
            throw new ArgumentException("Duplicate products are not allowed in the same purchase invoice.");

        var purchaseDate = request.PurchaseDate ?? DateTime.UtcNow;
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var invoiceNumber = await DocumentNumberGenerator.NextNumberAsync(
                _unitOfWork,
                "PUR",
                purchaseDate,
                _unitOfWork.Purchases.Query().Select(p => p.InvoiceNumber),
                ct);

            var purchase = new Purchase
            {
                InvoiceNumber = invoiceNumber,
                SupplierName = request.SupplierName.Trim(),
                PurchaseDate = purchaseDate,
                Status = DocumentStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedByUserId = userId,
                CreatedAt = now
            };

            decimal subtotal = 0m;
            var pendingMovements = new List<(PurchaseItem Item, int BalanceAfter, decimal UnitCost)>();

            foreach (var line in request.Items)
            {
                var unitCost = decimal.Round(line.UnitCost, 4, MidpointRounding.AwayFromZero);
                var lineTotal = decimal.Round(line.Quantity * unitCost, 2, MidpointRounding.AwayFromZero);
                subtotal += lineTotal;

                var (newBalance, _) = await StockLedgerHelper.ApplyInboundWithMwaAsync(
                    _unitOfWork,
                    line.ProductId,
                    line.Quantity,
                    unitCost,
                    requireActive: true,
                    ct);

                var item = new PurchaseItem
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitCost = unitCost,
                    LineTotal = lineTotal
                };

                purchase.Items.Add(item);
                pendingMovements.Add((item, newBalance, unitCost));
            }

            purchase.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
            purchase.Total = purchase.Subtotal;

            await _unitOfWork.Purchases.AddAsync(purchase, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var (item, balanceAfter, unitCost) in pendingMovements)
            {
                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.Purchase,
                    QuantityIn = item.Quantity,
                    QuantityOut = 0,
                    UnitCost = unitCost,
                    BalanceAfter = balanceAfter,
                    PurchaseItemId = item.PurchaseItemId,
                    MovementDate = purchaseDate,
                    CreatedByUserId = userId
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(purchase.PurchaseId, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    public async Task<PurchaseDto> CancelAsync(int id, string adminUserId, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var purchase = await _unitOfWork.Purchases.Query(asNoTracking: false)
                .Include(p => p.Items)
                .Include(p => p.PurchaseReturns)
                .FirstOrDefaultAsync(p => p.PurchaseId == id, ct)
                ?? throw new KeyNotFoundException($"Purchase invoice with ID {id} was not found.");

            if (purchase.Status == DocumentStatus.Cancelled)
                throw new ConflictException($"Purchase invoice '{purchase.InvoiceNumber}' is already cancelled.");

            if (purchase.PurchaseReturns.Any())
            {
                throw new ConflictException(
                    $"Cannot cancel purchase invoice '{purchase.InvoiceNumber}' because purchase returns have already been recorded against it.");
            }

            var now = DateTime.UtcNow;

            foreach (var item in purchase.Items)
            {
                var balanceAfter = await StockLedgerHelper.ReversePurchaseWithMwaAsync(
                    _unitOfWork,
                    item.ProductId,
                    item.Quantity,
                    item.UnitCost,
                    "cancel purchase",
                    ct);

                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.CancellationReversal,
                    QuantityIn = 0,
                    QuantityOut = item.Quantity,
                    UnitCost = item.UnitCost,
                    BalanceAfter = balanceAfter,
                    PurchaseItemId = item.PurchaseItemId,
                    MovementDate = now,
                    CreatedByUserId = adminUserId
                }, ct);
            }

            purchase.Status = DocumentStatus.Cancelled;
            purchase.CancelledByUserId = adminUserId;
            purchase.CancelledAt = now;

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(id, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private static IQueryable<PurchaseDto> ProjectPurchases(IQueryable<Purchase> query)
        => query.Select(p => new PurchaseDto
        {
            PurchaseId = p.PurchaseId,
            InvoiceNumber = p.InvoiceNumber,
            SupplierName = p.SupplierName,
            PurchaseDate = p.PurchaseDate,
            Subtotal = p.Subtotal,
            Total = p.Total,
            Status = p.Status.ToString(),
            Notes = p.Notes,
            CreatedByUserId = p.CreatedByUserId,
            CreatedByUserName = p.CreatedByUser.UserName ?? string.Empty,
            CreatedAt = p.CreatedAt,
            CancelledByUserId = p.CancelledByUserId,
            CancelledByUserName = p.CancelledByUser != null ? p.CancelledByUser.UserName : null,
            CancelledAt = p.CancelledAt,
            Items = p.Items.Select(i => new PurchaseItemDto
            {
                PurchaseItemId = i.PurchaseItemId,
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                SKU = i.Product.SKU,
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
                LineTotal = i.LineTotal
            }).ToList()
        });
}
