using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Products;
using StoreManagement.Models;
using StoreManagement.Repository;

namespace StoreManagement.Services.Products;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ProductDto>> GetPagedAsync(
        string? search,
        int? categoryId,
        bool? isActive,
        bool lowStockOnly,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<ProductDto>.Normalize(pageNumber, pageSize);

        var query = _unitOfWork.Products.Query();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.SKU != null && p.SKU.Contains(term)) ||
                p.Category.Name.Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        if (lowStockOnly)
        {
            query = query.Where(p => p.IsActive && p.CurrentStock <= p.MinimumStockLevel);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new ProductDto
            {
                ProductId = p.ProductId,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                Name = p.Name,
                SKU = p.SKU,
                Description = p.Description,
                SellingPrice = p.SellingPrice,
                MinimumStockLevel = p.MinimumStockLevel,
                CurrentStock = p.CurrentStock,
                AverageCost = p.AverageCost,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(ct);

        return new PagedResult<ProductDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _unitOfWork.Products.Query()
            .Where(p => p.ProductId == id)
            .Select(p => new ProductDto
            {
                ProductId = p.ProductId,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                Name = p.Name,
                SKU = p.SKU,
                Description = p.Description,
                SellingPrice = p.SellingPrice,
                MinimumStockLevel = p.MinimumStockLevel,
                CurrentStock = p.CurrentStock,
                AverageCost = p.AverageCost,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        return product ?? throw new KeyNotFoundException($"Product with ID {id} was not found.");
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequestDto request, CancellationToken ct = default)
    {
        await EnsureActiveCategoryExistsAsync(request.CategoryId, ct);

        var normalizedSku = NormalizeOptionalText(request.SKU);
        if (normalizedSku is not null)
        {
            var duplicateSku = await _unitOfWork.Products.AnyAsync(
                p => p.SKU != null && p.SKU.ToLower() == normalizedSku.ToLower(), ct);

            if (duplicateSku)
                throw new ConflictException($"SKU '{normalizedSku}' is already assigned to another product.");
        }

        var product = new Product
        {
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            SKU = normalizedSku,
            Description = NormalizeOptionalText(request.Description),
            SellingPrice = decimal.Round(request.SellingPrice, 2, MidpointRounding.AwayFromZero),
            MinimumStockLevel = request.MinimumStockLevel,
            CurrentStock = 0,
            AverageCost = 0m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Products.AddAsync(product, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(product.ProductId, ct);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequestDto request, CancellationToken ct = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Product with ID {id} was not found.");

        if (product.CategoryId != request.CategoryId)
        {
            await EnsureActiveCategoryExistsAsync(request.CategoryId, ct);
        }

        var normalizedSku = NormalizeOptionalText(request.SKU);
        if (normalizedSku is not null)
        {
            var duplicateSku = await _unitOfWork.Products.AnyAsync(
                p => p.ProductId != id && p.SKU != null && p.SKU.ToLower() == normalizedSku.ToLower(), ct);

            if (duplicateSku)
                throw new ConflictException($"SKU '{normalizedSku}' is already assigned to another product.");
        }

        product.CategoryId = request.CategoryId;
        product.Name = request.Name.Trim();
        product.SKU = normalizedSku;
        product.Description = NormalizeOptionalText(request.Description);
        product.SellingPrice = decimal.Round(request.SellingPrice, 2, MidpointRounding.AwayFromZero);
        product.MinimumStockLevel = request.MinimumStockLevel;
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<ProductDto> SetActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Product with ID {id} was not found.");

        product.IsActive = isActive;
        product.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Product with ID {id} was not found.");

        var isReferenced =
            product.CurrentStock > 0 ||
            await _unitOfWork.OpeningStockItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _unitOfWork.PurchaseItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _unitOfWork.SaleItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _unitOfWork.PurchaseReturnItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _unitOfWork.SalesReturnItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _unitOfWork.StockMovements.AnyAsync(m => m.ProductId == id, ct);

        if (isReferenced)
        {
            throw new ConflictException(
                "Cannot delete a product with stock or historical document references. Deactivate the product instead.");
        }

        _unitOfWork.Products.Remove(product);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task EnsureActiveCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        var category = await _unitOfWork.Categories.FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct);
        if (category is null)
            throw new KeyNotFoundException($"Category with ID {categoryId} was not found.");

        if (!category.IsActive)
            throw new InvalidOperationException($"Category '{category.Name}' is inactive.");
    }

    private static string? NormalizeOptionalText(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
