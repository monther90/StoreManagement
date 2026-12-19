using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreManagement.Common.Constants;
using StoreManagement.DTOs.Reports;
using StoreManagement.Services.Reports;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("stock")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(StockReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStockReport(
        [FromQuery] int? categoryId = null,
        CancellationToken ct = default)
    {
        var report = await _reportService.GetStockReportAsync(lowStockOnly: false, categoryId, ct);
        return Ok(report);
    }

    [HttpGet("low-stock")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [ProducesResponseType(typeof(StockReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLowStockReport(
        [FromQuery] int? categoryId = null,
        CancellationToken ct = default)
    {
        var report = await _reportService.GetStockReportAsync(lowStockOnly: true, categoryId, ct);
        return Ok(report);
    }

    [HttpGet("sales")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(SalesSummaryReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSalesSummary(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var report = await _reportService.GetSalesSummaryAsync(fromDate, toDate, ct);
        return Ok(report);
    }

    [HttpGet("purchases")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(PurchaseSummaryReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPurchaseSummary(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var report = await _reportService.GetPurchaseSummaryAsync(fromDate, toDate, ct);
        return Ok(report);
    }
}
