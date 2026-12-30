using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/lookups")]
public class LookupsController : ControllerBase
{
    private readonly ClaimsDbContext _db;

    public LookupsController(ClaimsDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<LookupsDto>> Get(CancellationToken ct)
    {
        var adjusters = await _db.Adjusters
            .OrderBy(a => a.FullName)
            .Select(a => new AdjusterDto(a.Id, a.FullName, a.Email, a.Phone))
            .ToListAsync(ct);

        var claimants = await _db.Claimants
            .OrderBy(c => c.FullName)
            .Select(c => new ClaimantDto(c.Id, c.FullName, c.Email, c.Phone,
                c.Address, c.City, c.PostalCode, c.Country))
            .ToListAsync(ct);

        var policies = await _db.Policies
            .OrderBy(p => p.PolicyNumber)
            .Select(p => new PolicyDto(p.Id, p.PolicyNumber, p.PolicyType, p.Market,
                p.CoverageLimit, p.Premium, p.StartDate, p.EndDate))
            .ToListAsync(ct);

        var transitions = Enum.GetValues<ClaimStatus>()
            .ToDictionary(
                s => s.ToString(),
                s => ClaimStatusMachine.NextStatuses(s).Select(x => x.ToString()).ToList() as IReadOnlyList<string>);

        return Ok(new LookupsDto(
            Markets: Enum.GetNames<Market>(),
            ClaimTypes: Enum.GetNames<ClaimType>(),
            ClaimStatuses: Enum.GetNames<ClaimStatus>(),
            AllowedTransitions: transitions,
            Priorities: Enum.GetNames<ClaimPriority>(),
            Adjusters: adjusters,
            Claimants: claimants,
            Policies: policies));
    }
}
