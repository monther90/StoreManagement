using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Products;
using StoreManagement.Services.Products;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    /// <summary>
    /// Lists products with search, category, active, low-stock filters, and pagination (Admin &amp; Manager).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] bool lowStockOnly = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _productService.GetPagedAsync(search, categoryId, isActive, lowStockOnly, pageNumber, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets a single product by ID (Admin &amp; Manager).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct = default)
    {
        var product = await _productService.GetByIdAsync(id, ct);
        return Ok(product);
    }

    /// <summary>
    /// Creates a new product with initial stock = 0 (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequestDto request, CancellationToken ct = default)
    {
        var created = await _productService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.ProductId }, created);
    }

    /// <summary>
    /// Updates product metadata, selling price, minimum stock level, and active state (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequestDto request, CancellationToken ct = default)
    {
        var updated = await _productService.UpdateAsync(id, request, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates a product without breaking historical documents (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct = default)
    {
        var updated = await _productService.SetActiveAsync(id, false, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Reactivates a product (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/activate")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(int id, CancellationToken ct = default)
    {
        var updated = await _productService.SetActiveAsync(id, true, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Deletes an unreferenced product with zero stock. Rejects with 409 Conflict if referenced by stock/documents (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await _productService.DeleteAsync(id, ct);
        return NoContent();
    }
}
