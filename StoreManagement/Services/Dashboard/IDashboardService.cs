using StoreManagement.DTOs.Dashboard;

namespace StoreManagement.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default);
}
