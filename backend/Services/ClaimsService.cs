using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Services;

public class ClaimsService
{
    private readonly ClaimsDbContext _db;

    public ClaimsService(ClaimsDbContext db) => _db = db;

    private static int DaysOpen(Claim c) =>
        (ClaimStatusMachine.IsOpen(c.Status) ? DateTime.UtcNow : c.ClosedAt ?? DateTime.UtcNow)
            .Subtract(c.ReportedDate).Days;

    public async Task<PagedResult<ClaimListItemDto>> GetClaimsAsync(
        ClaimStatus? status, Market? market, ClaimType? type, int? adjusterId,
        string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Claims
            .Include(c => c.Claimant)
            .Include(c => c.Policy)
            .Include(c => c.AssignedAdjuster)
            .AsQueryable();

        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (market.HasValue) query = query.Where(c => c.Market == market.Value);
        if (type.HasValue) query = query.Where(c => c.ClaimType == type.Value);
        if (adjusterId.HasValue) query = query.Where(c => c.AssignedAdjusterId == adjusterId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(c =>
                c.ClaimNumber.Contains(s) ||
                c.Claimant.FullName.Contains(s) ||
                c.Policy.PolicyNumber.Contains(s) ||
                c.Description.Contains(s));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.ReportedDate)
            .ThenBy(c => c.ClaimNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<ClaimListItemDto>(
            items.Select(ToListItem).ToList(), total, page, pageSize);
    }

    public async Task<ClaimDetailDto?> GetClaimAsync(int id, CancellationToken ct = default)
    {
        var claim = await _db.Claims
            .Include(c => c.Claimant)
            .Include(c => c.Policy)
            .Include(c => c.AssignedAdjuster)
            .Include(c => c.Events.OrderBy(e => e.OccurredAt))
            .Include(c => c.Documents.OrderByDescending(d => d.UploadedAt))
            .Include(c => c.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        return claim is null ? null : ToDetail(claim);
    }

    public async Task<ClaimDetailDto> CreateClaimAsync(CreateClaimRequest req, CancellationToken ct = default)
    {
        if (req.ClaimAmount < 0)
            throw new ArgumentException("Claim amount cannot be negative.");

        var claimant = new Claimant
        {
            FullName = req.Claimant.FullName,
            Email = req.Claimant.Email,
            Phone = req.Claimant.Phone,
            Address = req.Claimant.Address,
            City = req.Claimant.City,
            PostalCode = req.Claimant.PostalCode,
            Country = req.Claimant.Country
        };

        var policy = new Policy
        {
            PolicyNumber = req.Policy.PolicyNumber,
            PolicyType = req.Policy.PolicyType,
            Market = req.Policy.Market,
            CoverageLimit = req.Policy.CoverageLimit,
            Premium = req.Policy.Premium,
            StartDate = req.Policy.StartDate,
            EndDate = req.Policy.EndDate
        };

        var adjusterExists = await _db.Adjusters.AnyAsync(a => a.Id == req.AssignedAdjusterId, ct);
        if (!adjusterExists)
            throw new ArgumentException("Assigned adjuster does not exist.");

        var claim = new Claim
        {
            ClaimNumber = await NextClaimNumberAsync(ct),
            ClaimType = req.ClaimType,
            Status = ClaimStatus.Reported,
            Priority = req.Priority,
            Description = req.Description,
            LossDate = req.LossDate,
            ReportedDate = req.ReportedDate ?? DateTime.UtcNow,
            ClaimAmount = req.ClaimAmount,
            ReserveAmount = req.ReserveAmount,
            Currency = req.Currency,
            Market = req.Market,
            Claimant = claimant,
            Policy = policy,
            AssignedAdjusterId = req.AssignedAdjusterId
        };

        claim.Events.Add(new ClaimEvent
        {
            Type = ClaimEventType.Created,
            Description = $"Claim {claim.ClaimNumber} reported.",
            Actor = "System",
            OccurredAt = claim.ReportedDate
        });

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync(ct);
        return (await GetClaimAsync(claim.Id, ct))!;
    }

    public async Task<ClaimDetailDto?> UpdateClaimAsync(int id, UpdateClaimRequest req, CancellationToken ct = default)
    {
        var claim = await _db.Claims
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (claim is null) return null;
        if (ClaimStatusMachine.IsTerminal(claim.Status))
            throw new InvalidOperationException("Cannot update a claim in a terminal state.");

        if (req.Description is not null) claim.Description = req.Description;
        if (req.Priority.HasValue) claim.Priority = req.Priority.Value;
        if (req.ClaimAmount.HasValue) claim.ClaimAmount = req.ClaimAmount.Value;
        if (req.ReserveAmount.HasValue) claim.ReserveAmount = req.ReserveAmount.Value;
        if (req.ApprovedAmount.HasValue) claim.ApprovedAmount = req.ApprovedAmount.Value;

        if (req.AssignedAdjusterId.HasValue && req.AssignedAdjusterId != claim.AssignedAdjusterId)
        {
            var adjuster = await _db.Adjusters.FindAsync([req.AssignedAdjusterId.Value], ct)
                ?? throw new ArgumentException("Assigned adjuster does not exist.");
            var previous = claim.AssignedAdjusterId;
            claim.AssignedAdjusterId = adjuster.Id;
            claim.Events.Add(new ClaimEvent
            {
                Type = ClaimEventType.AssignmentChange,
                Description = $"Reassigned from adjuster #{previous} to {adjuster.FullName}.",
                Actor = "System"
            });
        }

        claim.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetClaimAsync(claim.Id, ct);
    }

    public async Task<ClaimDetailDto?> ChangeStatusAsync(int id, StatusChangeRequest req, CancellationToken ct = default)
    {
        var claim = await _db.Claims
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (claim is null) return null;

        if (!ClaimStatusMachine.CanTransition(claim.Status, req.TargetStatus))
            throw new InvalidOperationException(
                $"Cannot transition claim from {claim.Status} to {req.TargetStatus}. " +
                $"Allowed next statuses: {string.Join(", ", ClaimStatusMachine.NextStatuses(claim.Status))}.");

        var from = claim.Status;
        claim.Status = req.TargetStatus;
        claim.UpdatedAt = DateTime.UtcNow;

        if (ClaimStatusMachine.IsTerminal(req.TargetStatus))
            claim.ClosedAt = DateTime.UtcNow;

        var actor = string.IsNullOrWhiteSpace(req.Actor) ? "Claims Adjuster" : req.Actor;
        claim.Events.Add(new ClaimEvent
        {
            Type = ClaimEventType.StatusChange,
            Description = $"Status changed {from} → {req.TargetStatus}." +
                          (string.IsNullOrWhiteSpace(req.Note) ? string.Empty : $" Note: {req.Note}"),
            Actor = actor
        });

        await _db.SaveChangesAsync(ct);
        return await GetClaimAsync(claim.Id, ct);
    }

    public async Task<ClaimDetailDto?> AddNoteAsync(int id, AddNoteRequest req, CancellationToken ct = default)
    {
        var claim = await _db.Claims
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (claim is null) return null;
        if (ClaimStatusMachine.IsTerminal(claim.Status))
            throw new InvalidOperationException("Cannot add notes to a claim in a terminal state.");

        claim.Events.Add(new ClaimEvent
        {
            Type = ClaimEventType.Note,
            Description = req.Note,
            Actor = string.IsNullOrWhiteSpace(req.Actor) ? "Claims Adjuster" : req.Actor
        });
        claim.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetClaimAsync(claim.Id, ct);
    }

    private async Task<string> NextClaimNumberAsync(CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"CLM-{year}-";
        var max = await _db.Claims
            .Where(c => c.ClaimNumber.StartsWith(prefix))
            .Select(c => c.ClaimNumber)
            .ToListAsync(ct);
        var next = max.Select(n => int.TryParse(n[prefix.Length..], out var v) ? v : 0).DefaultIfEmpty(0).Max() + 1;
        return $"{prefix}{next:D4}";
    }

    private static ClaimListItemDto ToListItem(Claim c) => new(
        c.Id, c.ClaimNumber, c.ClaimType, c.Status, c.Priority, c.Market,
        c.Claimant.FullName, c.Policy.PolicyNumber, c.ClaimAmount, c.ReserveAmount, c.Currency,
        c.LossDate, c.ReportedDate, DaysOpen(c), c.AssignedAdjuster.FullName);

    private static ClaimDetailDto ToDetail(Claim c) => new(
        c.Id, c.ClaimNumber, c.ClaimType, c.Status,
        ClaimStatusMachine.NextStatuses(c.Status),
        c.Priority, c.Description, c.LossDate, c.ReportedDate,
        c.ClaimAmount, c.ReserveAmount, c.ApprovedAmount, c.Currency, c.Market,
        DaysOpen(c),
        new ClaimantDto(c.Claimant.Id, c.Claimant.FullName, c.Claimant.Email, c.Claimant.Phone,
            c.Claimant.Address, c.Claimant.City, c.Claimant.PostalCode, c.Claimant.Country),
        new PolicyDto(c.Policy.Id, c.Policy.PolicyNumber, c.Policy.PolicyType, c.Policy.Market,
            c.Policy.CoverageLimit, c.Policy.Premium, c.Policy.StartDate, c.Policy.EndDate),
        new AdjusterDto(c.AssignedAdjuster.Id, c.AssignedAdjuster.FullName, c.AssignedAdjuster.Email, c.AssignedAdjuster.Phone),
        c.Events.OrderBy(e => e.OccurredAt).Select(e => new ClaimEventDto(e.Id, e.Type, e.Description, e.Actor, e.OccurredAt)).ToList(),
        c.Documents.OrderByDescending(d => d.UploadedAt).Select(d => new ClaimDocumentDto(
            d.Id, d.FileName, d.ContentType, d.SizeBytes, d.UploadedBy, d.UploadedAt,
            $"/api/documents/{d.Id}/download")).ToList(),
        c.Messages.OrderBy(m => m.SentAt).Select(m => new RepairerMessageDto(
            m.Id, m.Direction, m.AuthorName, m.RepairerCompany, m.Body, m.SentAt)).ToList(),
        c.CreatedAt, c.UpdatedAt, c.ClosedAt);
}
