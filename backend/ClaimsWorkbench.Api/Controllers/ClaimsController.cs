using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly ClaimsService _claims;

    public ClaimsController(ClaimsService claims) => _claims = claims;

    [HttpGet]
    public async Task<ActionResult<PagedResult<ClaimListItemDto>>> GetClaims(
        [FromQuery] ClaimStatus? status,
        [FromQuery] Market? market,
        [FromQuery] ClaimType? type,
        [FromQuery] int? adjusterId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return Ok(await _claims.GetClaimsAsync(status, market, type, adjusterId, search, page, pageSize, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimDetailDto>> GetClaim(int id, CancellationToken ct)
    {
        var claim = await _claims.GetClaimAsync(id, ct);
        return claim is null ? NotFound() : Ok(claim);
    }

    [HttpPost]
    public async Task<ActionResult<ClaimDetailDto>> CreateClaim(CreateClaimRequest req, CancellationToken ct)
    {
        try
        {
            var claim = await _claims.CreateClaimAsync(req, ct);
            return CreatedAtAction(nameof(GetClaim), new { id = claim.Id }, claim);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClaimDetailDto>> UpdateClaim(int id, UpdateClaimRequest req, CancellationToken ct)
    {
        try
        {
            var claim = await _claims.UpdateClaimAsync(id, req, ct);
            return claim is null ? NotFound() : Ok(claim);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id:int}/status")]
    public async Task<ActionResult<ClaimDetailDto>> ChangeStatus(int id, StatusChangeRequest req, CancellationToken ct)
    {
        try
        {
            var claim = await _claims.ChangeStatusAsync(id, req, ct);
            return claim is null ? NotFound() : Ok(claim);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPost("{id:int}/notes")]
    public async Task<ActionResult<ClaimDetailDto>> AddNote(int id, AddNoteRequest req, CancellationToken ct)
    {
        try
        {
            var claim = await _claims.AddNoteAsync(id, req, ct);
            return claim is null ? NotFound() : Ok(claim);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }
}
