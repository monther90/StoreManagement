using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Exceptions;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Categories;
using StoreManagement.Models;
using StoreManagement.Repository;

namespace StoreManagement.Services.Categories;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CategoryDto>> GetPagedAsync(
        string? search,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var (page, size) = PagedResult<CategoryDto>.Normalize(pageNumber, pageSize);

        var query = _unitOfWork.Categories.Query();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.Name.Contains(term) || (c.Description != null && c.Description.Contains(term)));
        }

        if (isActive.HasValue)
        {
            query = query.Where(c => c.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                ProductsCount = c.Products.Count
            })
            .ToListAsync(ct);

        return new PagedResult<CategoryDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Categories.Query()
            .Where(c => c.CategoryId == id)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                ProductsCount = c.Products.Count
            })
            .FirstOrDefaultAsync(ct);

        return category ?? throw new KeyNotFoundException($"Category with ID {id} was not found.");
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequestDto request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var duplicate = await _unitOfWork.Categories.AnyAsync(
            c => c.Name.ToLower() == name.ToLower(), ct);

        if (duplicate)
            throw new ConflictException($"Category '{name}' already exists.");

        var category = new Category
        {
            Name = name,
            Description = NormalizeOptionalText(request.Description),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Categories.AddAsync(category, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(category.CategoryId, ct);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequestDto request, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Category with ID {id} was not found.");

        var name = request.Name.Trim();
        var duplicate = await _unitOfWork.Categories.AnyAsync(
            c => c.CategoryId != id && c.Name.ToLower() == name.ToLower(), ct);

        if (duplicate)
            throw new ConflictException($"Category '{name}' already exists.");

        category.Name = name;
        category.Description = NormalizeOptionalText(request.Description);
        category.IsActive = request.IsActive;

        _unitOfWork.Categories.Update(category);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<CategoryDto> SetActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Category with ID {id} was not found.");

        category.IsActive = isActive;
        _unitOfWork.Categories.Update(category);
        await _unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
            ?? throw new KeyNotFoundException($"Category with ID {id} was not found.");

        var hasProducts = await _unitOfWork.Products.AnyAsync(p => p.CategoryId == id, ct);
        if (hasProducts)
        {
            throw new ConflictException(
                "Cannot delete a category that has products assigned to it. Deactivate the category instead.");
        }

        _unitOfWork.Categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static string? NormalizeOptionalText(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
