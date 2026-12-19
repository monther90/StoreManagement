using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.Common.Pagination;
using StoreManagement.DTOs.OpeningStocks;
using StoreManagement.Services.OpeningStocks;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/opening-stocks")]
[Authorize(Roles = AppRoles.Admin)]
public class OpeningStocksController : ControllerBase
{
    private readonly IOpeningStockService _openingStockService;

    public OpeningStocksController(IOpeningStockService openingStockService)
    {
        _openingStockService = openingStockService;
    }

    /// <summary>
    /// Lists opening stock setup documents (Admin only).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OpeningStockDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _openingStockService.GetPagedAsync(pageNumber, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets an opening stock document by ID (Admin only).
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OpeningStockDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct = default)
    {
        var doc = await _openingStockService.GetByIdAsync(id, ct);
        return Ok(doc);
    }

    /// <summary>
    /// Creates and confirms an opening stock document, updating product stock, average cost, and movements atomically (Admin only).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OpeningStockDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateOpeningStockRequestDto request, CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var created = await _openingStockService.CreateAsync(request, userId, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.OpeningStockId }, created);
    }
}
