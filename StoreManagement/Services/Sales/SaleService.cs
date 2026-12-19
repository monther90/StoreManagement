using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Common.Helpers;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Sales;
using StoreManagement.Enums;
using StoreManagement.Models;
using StoreManagement.Repository;
using StoreManagement.Services.Inventory;

namespace StoreManagement.Services.Sales;

public class SaleService : ISaleService
{
    private readonly IUnitOfWork _unitOfWork;

    public SaleService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<SaleDto>> GetPagedAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<SaleDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.Sales.Query();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.InvoiceNumber.Contains(term) ||
                (s.CustomerName != null && s.CustomerName.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<DocumentStatus>(status.Trim(), ignoreCase: true, out var parsedStatus))
                throw new ArgumentException($"Invalid status '{status}'.");

            query = query.Where(s => s.Status == parsedStatus);
        }

        if (fromDate.HasValue)
            query = query.Where(s => s.SaleDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(s => s.SaleDate <= toDate.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await ProjectSales(query)
            .OrderByDescending(s => s.SaleId)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return new PagedResult<SaleDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<SaleDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var sale = await ProjectSales(_unitOfWork.Sales.Query().Where(s => s.SaleId == id))
            .FirstOrDefaultAsync(ct);

        return sale ?? throw new KeyNotFoundException($"Sale invoice with ID {id} was not found.");
    }

    public async Task<SaleDto> CreateAsync(CreateSaleRequestDto request, string userId, CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            throw new ArgumentException("At least one sale item is required.");

        if (request.Items.Select(i => i.ProductId).Distinct().Count() != request.Items.Count)
            throw new ArgumentException("Duplicate products are not allowed in the same sale invoice.");

        var saleDate = request.SaleDate ?? DateTime.UtcNow;
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var invoiceNumber = await DocumentNumberGenerator.NextNumberAsync(
                _unitOfWork,
                "SAL",
                saleDate,
                _unitOfWork.Sales.Query().Select(s => s.InvoiceNumber),
                ct);

            var sale = new Sale
            {
                InvoiceNumber = invoiceNumber,
                CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? null : request.CustomerName.Trim(),
                SaleDate = saleDate,
                Status = DocumentStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedByUserId = userId,
                CreatedAt = now
            };

            decimal subtotal = 0m;
            var pendingMovements = new List<(SaleItem Item, int BalanceAfter, decimal UnitCostAtSale)>();

            // Deterministic ordering prevents deadlocks when concurrent sales touch overlapping products
            foreach (var line in request.Items.OrderBy(i => i.ProductId))
            {
                var (balanceAfter, sellingPrice, averageCost) = await StockLedgerHelper.DecrementForSaleAsync(
                    _unitOfWork,
                    line.ProductId,
                    line.Quantity,
                    ct);

                var lineTotal = decimal.Round(line.Quantity * sellingPrice, 2, MidpointRounding.AwayFromZero);
                var lineCogs = decimal.Round(line.Quantity * averageCost, 2, MidpointRounding.AwayFromZero);
                subtotal += lineTotal;

                var item = new SaleItem
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitSellingPrice = sellingPrice,
                    UnitCostAtSale = averageCost,
                    LineTotal = lineTotal,
                    LineCOGS = lineCogs
                };

                sale.Items.Add(item);
                pendingMovements.Add((item, balanceAfter, averageCost));
            }

            sale.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
            sale.Total = sale.Subtotal;

            await _unitOfWork.Sales.AddAsync(sale, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var (item, balanceAfter, unitCostAtSale) in pendingMovements)
            {
                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.Sale,
                    QuantityIn = 0,
                    QuantityOut = item.Quantity,
                    UnitCost = unitCostAtSale,
                    BalanceAfter = balanceAfter,
                    SaleItemId = item.SaleItemId,
                    MovementDate = saleDate,
                    CreatedByUserId = userId
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(sale.SaleId, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    public async Task<SaleDto> CancelAsync(int id, string adminUserId, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var sale = await _unitOfWork.Sales.Query(asNoTracking: false)
                .Include(s => s.Items)
                .Include(s => s.SalesReturns)
                .FirstOrDefaultAsync(s => s.SaleId == id, ct)
                ?? throw new KeyNotFoundException($"Sale invoice with ID {id} was not found.");

            if (sale.Status == DocumentStatus.Cancelled)
                throw new ConflictException($"Sale invoice '{sale.InvoiceNumber}' is already cancelled.");

            if (sale.SalesReturns.Any())
            {
                throw new ConflictException(
                    $"Cannot cancel sale invoice '{sale.InvoiceNumber}' because sales returns have already been recorded against it.");
            }

            var now = DateTime.UtcNow;

            foreach (var item in sale.Items.OrderBy(i => i.ProductId))
            {
                var balanceAfter = await StockLedgerHelper.IncrementStockOnlyAsync(
                    _unitOfWork,
                    item.ProductId,
                    item.Quantity,
                    ct);

                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.CancellationReversal,
                    QuantityIn = item.Quantity,
                    QuantityOut = 0,
                    UnitCost = item.UnitCostAtSale,
                    BalanceAfter = balanceAfter,
                    SaleItemId = item.SaleItemId,
                    MovementDate = now,
                    CreatedByUserId = adminUserId
                }, ct);
            }

            sale.Status = DocumentStatus.Cancelled;
            sale.CancelledByUserId = adminUserId;
            sale.CancelledAt = now;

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

    private static IQueryable<SaleDto> ProjectSales(IQueryable<Sale> query)
        => query.Select(s => new SaleDto
        {
            SaleId = s.SaleId,
            InvoiceNumber = s.InvoiceNumber,
            CustomerName = s.CustomerName,
            SaleDate = s.SaleDate,
            Subtotal = s.Subtotal,
            Total = s.Total,
            Status = s.Status.ToString(),
            Notes = s.Notes,
            CreatedByUserId = s.CreatedByUserId,
            CreatedByUserName = s.CreatedByUser.UserName ?? string.Empty,
            CreatedAt = s.CreatedAt,
            CancelledByUserId = s.CancelledByUserId,
            CancelledByUserName = s.CancelledByUser != null ? s.CancelledByUser.UserName : null,
            CancelledAt = s.CancelledAt,
            Items = s.Items.Select(i => new SaleItemDto
            {
                SaleItemId = i.SaleItemId,
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                SKU = i.Product.SKU,
                Quantity = i.Quantity,
                UnitSellingPrice = i.UnitSellingPrice,
                UnitCostAtSale = i.UnitCostAtSale,
                LineTotal = i.LineTotal,
                LineCOGS = i.LineCOGS
            }).ToList()
        });
}
