using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Helpers;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.OpeningStocks;
using StoreManagement.Enums;
using StoreManagement.Models;
using StoreManagement.Repository;
using StoreManagement.Services.Inventory;

namespace StoreManagement.Services.OpeningStocks;

public class OpeningStockService : IOpeningStockService
{
    private readonly IUnitOfWork _unitOfWork;

    public OpeningStockService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<OpeningStockDto>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var (page, size) = PagedResult<OpeningStockDto>.Normalize(pageNumber, pageSize);
        var query = _unitOfWork.OpeningStocks.Query();
        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(o => o.OpeningStockId)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(o => new OpeningStockDto
            {
                OpeningStockId = o.OpeningStockId,
                ReferenceNumber = o.ReferenceNumber,
                OpeningDate = o.OpeningDate,
                Status = o.Status.ToString(),
                Notes = o.Notes,
                TotalValue = o.Items.Sum(i => i.LineTotal),
                CreatedByUserId = o.CreatedByUserId,
                CreatedByUserName = o.CreatedByUser.UserName ?? string.Empty,
                CreatedAt = o.CreatedAt,
                Items = o.Items.Select(i => new OpeningStockItemDto
                {
                    OpeningStockItemId = i.OpeningStockItemId,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    SKU = i.Product.SKU,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    LineTotal = i.LineTotal
                }).ToList()
            })
            .ToListAsync(ct);

        return new PagedResult<OpeningStockDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<OpeningStockDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var doc = await _unitOfWork.OpeningStocks.Query()
            .Where(o => o.OpeningStockId == id)
            .Select(o => new OpeningStockDto
            {
                OpeningStockId = o.OpeningStockId,
                ReferenceNumber = o.ReferenceNumber,
                OpeningDate = o.OpeningDate,
                Status = o.Status.ToString(),
                Notes = o.Notes,
                TotalValue = o.Items.Sum(i => i.LineTotal),
                CreatedByUserId = o.CreatedByUserId,
                CreatedByUserName = o.CreatedByUser.UserName ?? string.Empty,
                CreatedAt = o.CreatedAt,
                Items = o.Items.Select(i => new OpeningStockItemDto
                {
                    OpeningStockItemId = i.OpeningStockItemId,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    SKU = i.Product.SKU,
                    Quantity = i.Quantity,
                    UnitCost = i.UnitCost,
                    LineTotal = i.LineTotal
                }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        return doc ?? throw new KeyNotFoundException($"Opening stock document with ID {id} was not found.");
    }

    public async Task<OpeningStockDto> CreateAsync(CreateOpeningStockRequestDto request, string userId, CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            throw new ArgumentException("At least one product line is required.");

        if (request.Items.Select(i => i.ProductId).Distinct().Count() != request.Items.Count)
            throw new ArgumentException("Duplicate products are not allowed in the same opening stock document.");

        var openingDate = request.OpeningDate ?? DateTime.UtcNow;
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var refNumber = await DocumentNumberGenerator.NextNumberAsync(
                _unitOfWork,
                "OPN",
                openingDate,
                _unitOfWork.OpeningStocks.Query().Select(o => o.ReferenceNumber),
                ct);

            var openingStock = new OpeningStock
            {
                ReferenceNumber = refNumber,
                OpeningDate = openingDate,
                Status = DocumentStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedByUserId = userId,
                CreatedAt = now
            };

            var pendingBalances = new List<(OpeningStockItem Item, int BalanceAfter, decimal UnitCost)>();

            foreach (var line in request.Items)
            {
                var unitCost = decimal.Round(line.UnitCost, 4, MidpointRounding.AwayFromZero);
                var lineTotal = decimal.Round(line.Quantity * unitCost, 2, MidpointRounding.AwayFromZero);

                var (newBalance, _) = await StockLedgerHelper.ApplyInboundWithMwaAsync(
                    _unitOfWork,
                    line.ProductId,
                    line.Quantity,
                    unitCost,
                    requireActive: true,
                    ct);

                var item = new OpeningStockItem
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitCost = unitCost,
                    LineTotal = lineTotal
                };

                openingStock.Items.Add(item);
                pendingBalances.Add((item, newBalance, unitCost));
            }

            await _unitOfWork.OpeningStocks.AddAsync(openingStock, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var (item, balanceAfter, unitCost) in pendingBalances)
            {
                await _unitOfWork.StockMovements.AddAsync(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.OpeningStock,
                    QuantityIn = item.Quantity,
                    QuantityOut = 0,
                    UnitCost = unitCost,
                    BalanceAfter = balanceAfter,
                    OpeningStockItemId = item.OpeningStockItemId,
                    MovementDate = openingDate,
                    CreatedByUserId = userId
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return await GetByIdAsync(openingStock.OpeningStockId, ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }
}
