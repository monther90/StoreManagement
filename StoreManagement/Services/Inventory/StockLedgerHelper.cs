using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Repository;

namespace StoreManagement.Services.Inventory;

/// <summary>
/// Shared atomic SQL stock and Moving Weighted Average (MWA) helpers executed inside an active DB transaction.
/// Guarantees no-negative-stock at the database level and prevents concurrent lost updates.
/// </summary>
internal static class StockLedgerHelper
{
    public static async Task<(int NewStock, decimal NewAverageCost)> ApplyInboundWithMwaAsync(
        IUnitOfWork unitOfWork,
        int productId,
        int quantity,
        decimal unitCost,
        bool requireActive,
        CancellationToken ct = default)
    {
        var product = await unitOfWork.Products.Query()
            .Where(p => p.ProductId == productId)
            .Select(p => new
            {
                p.ProductId,
                p.Name,
                p.IsActive,
                p.CurrentStock,
                p.AverageCost,
                p.RowVersion
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"Product with ID {productId} was not found.");

        if (requireActive && !product.IsActive)
            throw new InvalidOperationException($"Product '{product.Name}' is inactive.");

        var newStock = checked(product.CurrentStock + quantity);
        var newAverageCost = product.CurrentStock == 0
            ? decimal.Round(unitCost, 4, MidpointRounding.AwayFromZero)
            : decimal.Round(
                ((product.CurrentStock * product.AverageCost) + (quantity * unitCost)) / newStock,
                4,
                MidpointRounding.AwayFromZero);

        var now = DateTime.UtcNow;
        var rowsAffected = unitOfWork.IsSqlServer
            ? await unitOfWork.ExecuteSqlInterpolatedAsync(
                $"UPDATE Products SET CurrentStock = {newStock}, AverageCost = {newAverageCost}, UpdatedAt = {now} WHERE ProductId = {productId} AND RowVersion = {product.RowVersion}",
                ct)
            : await unitOfWork.ExecuteSqlInterpolatedAsync(
                $"UPDATE Products SET CurrentStock = {newStock}, AverageCost = {newAverageCost}, UpdatedAt = {now} WHERE ProductId = {productId}",
                ct);

        if (rowsAffected == 0)
            throw new ConflictException($"Product '{product.Name}' was modified concurrently. Please retry.");

        return (newStock, newAverageCost);
    }

    public static async Task<(int BalanceAfter, decimal SellingPrice, decimal AverageCost)> DecrementForSaleAsync(
        IUnitOfWork unitOfWork,
        int productId,
        int quantity,
        CancellationToken ct = default)
    {
        var product = await unitOfWork.Products.Query()
            .Where(p => p.ProductId == productId)
            .Select(p => new
            {
                p.ProductId,
                p.Name,
                p.IsActive,
                p.SellingPrice,
                p.AverageCost,
                p.CurrentStock
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"Product with ID {productId} was not found.");

        if (!product.IsActive)
            throw new InvalidOperationException($"Product '{product.Name}' is inactive and cannot be sold.");

        if (product.CurrentStock < quantity)
        {
            throw new InvalidOperationException(
                $"Insufficient stock for '{product.Name}'. Available: {product.CurrentStock}, Requested: {quantity}.");
        }

        var now = DateTime.UtcNow;
        var rowsAffected = await unitOfWork.ExecuteSqlInterpolatedAsync(
            $"UPDATE Products SET CurrentStock = CurrentStock - {quantity}, UpdatedAt = {now} WHERE ProductId = {productId} AND IsActive = 1 AND CurrentStock >= {quantity}",
            ct);

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException(
                $"Insufficient stock or inactive state for product '{product.Name}'.");
        }

        var newBalance = await unitOfWork.Products.Query()
            .Where(p => p.ProductId == productId)
            .Select(p => p.CurrentStock)
            .FirstAsync(ct);

        return (newBalance, product.SellingPrice, product.AverageCost);
    }

    public static async Task<int> IncrementStockOnlyAsync(
        IUnitOfWork unitOfWork,
        int productId,
        int quantity,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var rowsAffected = await unitOfWork.ExecuteSqlInterpolatedAsync(
            $"UPDATE Products SET CurrentStock = CurrentStock + {quantity}, UpdatedAt = {now} WHERE ProductId = {productId}",
            ct);

        if (rowsAffected == 0)
            throw new KeyNotFoundException($"Product with ID {productId} was not found.");

        return await unitOfWork.Products.Query()
            .Where(p => p.ProductId == productId)
            .Select(p => p.CurrentStock)
            .FirstAsync(ct);
    }

    public static async Task<int> ReversePurchaseWithMwaAsync(
        IUnitOfWork unitOfWork,
        int productId,
        int quantity,
        decimal purchaseUnitCost,
        string operationLabel = "cancel purchase",
        CancellationToken ct = default)
    {
        var product = await unitOfWork.Products.Query()
            .Where(p => p.ProductId == productId)
            .Select(p => new
            {
                p.ProductId,
                p.Name,
                p.CurrentStock,
                p.AverageCost,
                p.RowVersion
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"Product with ID {productId} was not found.");

        if (product.CurrentStock < quantity)
        {
            throw new ConflictException(
                $"Cannot {operationLabel}: insufficient current stock for '{product.Name}'. Available: {product.CurrentStock}, Requested: {quantity}.");
        }

        var remainingStock = product.CurrentStock - quantity;
        decimal newAverageCost;
        if (remainingStock == 0)
        {
            newAverageCost = 0m;
        }
        else
        {
            var remainingValue = (product.CurrentStock * product.AverageCost) - (quantity * purchaseUnitCost);
            if (remainingValue < -0.01m)
            {
                throw new ConflictException(
                    $"Cannot {operationLabel} for '{product.Name}' because subsequent cost changes would produce a negative average cost.");
            }

            newAverageCost = remainingValue <= 0m
                ? 0m
                : decimal.Round(remainingValue / remainingStock, 4, MidpointRounding.AwayFromZero);
        }

        var now = DateTime.UtcNow;
        var rowsAffected = unitOfWork.IsSqlServer
            ? await unitOfWork.ExecuteSqlInterpolatedAsync(
                $"UPDATE Products SET CurrentStock = {remainingStock}, AverageCost = {newAverageCost}, UpdatedAt = {now} WHERE ProductId = {productId} AND CurrentStock >= {quantity} AND RowVersion = {product.RowVersion}",
                ct)
            : await unitOfWork.ExecuteSqlInterpolatedAsync(
                $"UPDATE Products SET CurrentStock = {remainingStock}, AverageCost = {newAverageCost}, UpdatedAt = {now} WHERE ProductId = {productId} AND CurrentStock >= {quantity}",
                ct);

        if (rowsAffected == 0)
        {
            throw new ConflictException(
                $"Cannot {operationLabel} for '{product.Name}' due to concurrent stock modification or insufficient stock. Please retry.");
        }

        return remainingStock;
    }
}
