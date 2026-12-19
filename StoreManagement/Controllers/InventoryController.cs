using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Inventory;
using StoreManagement.DTOs.Products;
using StoreManagement.Services.Inventory;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    /// <summary>
    /// Lists active inventory stock balances and low-stock flags (Admin &amp; Manager).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInventory(
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool lowStockOnly = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _inventoryService.GetInventoryAsync(search, categoryId, lowStockOnly, pageNumber, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Lists immutable stock movement audit entries (Admin only).
    /// </summary>
    [HttpGet("movements")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(PagedResult<StockMovementDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMovements(
        [FromQuery] int? productId = null,
        [FromQuery] string? movementType = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _inventoryService.GetMovementsAsync(productId, movementType, fromDate, toDate, pageNumber, pageSize, ct);
        return Ok(result);
    }
}
