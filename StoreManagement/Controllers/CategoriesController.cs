using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Categories;
using StoreManagement.Services.Categories;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>
    /// Lists categories with optional search, active filter, and pagination (Admin &amp; Manager).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(PagedResult<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _categoryService.GetPagedAsync(search, isActive, pageNumber, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets a single category by ID (Admin &amp; Manager).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct = default)
    {
        var category = await _categoryService.GetByIdAsync(id, ct);
        return Ok(category);
    }

    /// <summary>
    /// Creates a new category (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequestDto request, CancellationToken ct = default)
    {
        var created = await _categoryService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.CategoryId }, created);
    }

    /// <summary>
    /// Updates an existing category (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequestDto request, CancellationToken ct = default)
    {
        var updated = await _categoryService.UpdateAsync(id, request, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates a category without breaking existing products (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct = default)
    {
        var updated = await _categoryService.SetActiveAsync(id, false, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Reactivates a category (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/activate")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(int id, CancellationToken ct = default)
    {
        var updated = await _categoryService.SetActiveAsync(id, true, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Deletes an unused category. Rejects with 409 Conflict if products reference it (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await _categoryService.DeleteAsync(id, ct);
        return NoContent();
    }
}
