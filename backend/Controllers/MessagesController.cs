using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/claims/{claimId:int}/messages")]
public class MessagesController : ControllerBase
{
    private readonly ClaimsDbContext _db;

    public MessagesController(ClaimsDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RepairerMessageDto>>> GetMessages(int claimId, CancellationToken ct)
    {
        var claimExists = await _db.Claims.AnyAsync(c => c.Id == claimId, ct);
        if (!claimExists)
            return NotFound();

        var messages = await _db.RepairerMessages
            .Where(m => m.ClaimId == claimId)
            .OrderBy(m => m.SentAt)
            .ToListAsync(ct);

        return Ok(messages.Select(m => new RepairerMessageDto(
            m.Id, m.Direction, m.AuthorName, m.RepairerCompany, m.Body, m.SentAt)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<RepairerMessageDto>> AddMessage(int claimId, AddMessageRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { error = "Message body is required." });

        var claim = await _db.Claims.FindAsync([claimId], ct);
        if (claim is null)
            return NotFound();

        var message = new RepairerMessage
        {
            ClaimId = claimId,
            Direction = req.Direction,
            AuthorName = string.IsNullOrWhiteSpace(req.AuthorName) ? "Claims Adjuster" : req.AuthorName,
            RepairerCompany = req.RepairerCompany,
            Body = req.Body.Trim(),
            SentAt = DateTime.UtcNow
        };

        _db.RepairerMessages.Add(message);
        await _db.SaveChangesAsync(ct);

        return Ok(new RepairerMessageDto(
            message.Id, message.Direction, message.AuthorName,
            message.RepairerCompany, message.Body, message.SentAt));
    }
}
