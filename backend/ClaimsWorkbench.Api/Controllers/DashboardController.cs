using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly ClaimsDbContext _db;

    public DashboardController(ClaimsDbContext db) => _db = db;

    /// <summary>
    /// Caseload KPIs for the adjuster workbench. OutstandingLiability sums the
    /// adjuster reserve across all open claims — the figure the business uses to
    /// understand total exposure before settlement.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        var all = await _db.Claims.ToListAsync(ct);

        var open = all.Where(c => ClaimStatusMachine.IsOpen(c.Status)).ToList();
        var closed = all.Where(c => !ClaimStatusMachine.IsOpen(c.Status)).ToList();

        var byStatus = all.GroupBy(c => c.Status)
            .Select(g => new StatusCountDto(g.Key, g.Count())).ToList();
        var byMarket = all.GroupBy(c => c.Market)
            .Select(g => new MarketCountDto(g.Key, g.Count())).ToList();
        var byType = all.GroupBy(c => c.ClaimType)
            .Select(g => new TypeCountDto(g.Key, g.Count())).ToList();

        var dto = new DashboardDto(
            TotalClaims: all.Count,
            OpenClaims: open.Count,
            ClosedClaims: closed.Count,
            OutstandingLiability: open.Sum(c => FxRates.ToUsd(c.ReserveAmount ?? c.ClaimAmount, c.Currency)),
            TotalClaimedAmount: open.Sum(c => FxRates.ToUsd(c.ClaimAmount, c.Currency)),
            TotalApprovedAmount: open.Sum(c => FxRates.ToUsd(c.ApprovedAmount ?? 0m, c.Currency)),
            BaseCurrency: FxRates.BaseCurrency,
            HighPriorityOpen: open.Count(c => c.Priority is ClaimPriority.High or ClaimPriority.Urgent),
            AverageDaysOpen: open.Count == 0 ? 0 :
                open.Average(c => (DateTime.UtcNow - c.ReportedDate).TotalDays),
            ClaimsByStatus: byStatus,
            ClaimsByMarket: byMarket,
            ClaimsByType: byType);

        return Ok(dto);
    }
}
