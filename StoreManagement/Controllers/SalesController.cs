using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.Sales;
using StoreManagement.Services.Sales;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    /// <summary>
    /// Lists sales invoices with optional filters and pagination (Admin &amp; Manager).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(PagedResult<SaleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _saleService.GetPagedAsync(search, status, fromDate, toDate, pageNumber, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets a sales invoice by ID (Admin &amp; Manager).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct = default)
    {
        var sale = await _saleService.GetByIdAsync(id, ct);
        return Ok(sale);
    }

    /// <summary>
    /// Creates and confirms a sales invoice using authoritative DB prices/COGS and atomic stock validation (Admin &amp; Manager).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateSaleRequestDto request, CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var created = await _saleService.CreateAsync(request, userId, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.SaleId }, created);
    }

    /// <summary>
    /// Cancels a confirmed sales invoice if no returns exist and creates reversal movements (Admin only).
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct = default)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminUserId))
            return Unauthorized();

        var cancelled = await _saleService.CancelAsync(id, adminUserId, ct);
        return Ok(cancelled);
    }
}
