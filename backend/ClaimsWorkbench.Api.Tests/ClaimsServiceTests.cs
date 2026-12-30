using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Tests;

public class ClaimsServiceTests : IDisposable
{
    private readonly ClaimsDbContext _db;
    private readonly ClaimsService _service;
    private readonly Adjuster _adjuster;

    public ClaimsServiceTests()
    {
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ClaimsDbContext(options);
        _service = new ClaimsService(_db);

        _adjuster = new Adjuster { FullName = "Test Adjuster", Email = "adj@test.com" };
        _db.Adjusters.Add(_adjuster);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static CreateClaimRequest ValidRequest(int adjusterId) => new(
        ClaimType.Motor,
        ClaimPriority.Medium,
        "Test claim description",
        DateTime.UtcNow.AddDays(-5),
        null,
        5000m,
        4000m,
        "GBP",
        Market.UnitedKingdom,
        adjusterId,
        new NewClaimantRequest("Jane Doe", "jane@test.com", null, null, null, null, "UK"),
        new NewPolicyRequest("PY-TEST-1", ClaimType.Motor, Market.UnitedKingdom,
            50000m, 600m, DateTime.UtcNow.AddYears(-1), DateTime.UtcNow.AddYears(1)));

    [Fact]
    public async Task CreateClaim_AssignsNumberAndReportedStatus()
    {
        var created = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));

        Assert.StartsWith("CLM-", created.ClaimNumber);
        Assert.Equal(ClaimStatus.Reported, created.Status);
        Assert.Single(created.Events, e => e.Type == ClaimEventType.Created);
    }

    [Fact]
    public async Task CreateClaim_SequentialNumbersIncrement()
    {
        var first = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));
        var second = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));

        Assert.NotEqual(first.ClaimNumber, second.ClaimNumber);
    }

    [Fact]
    public async Task ChangeStatus_ValidTransition_UpdatesStatusAndTimeline()
    {
        var claim = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));

        var updated = await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.UnderReview, "triage done", null));

        Assert.Equal(ClaimStatus.UnderReview, updated!.Status);
        Assert.Contains(updated.Events, e =>
            e.Type == ClaimEventType.StatusChange && e.Description.Contains("UnderReview"));
    }

    [Fact]
    public async Task ChangeStatus_InvalidTransition_Throws()
    {
        var claim = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.ChangeStatusAsync(claim.Id,
                new StatusChangeRequest(ClaimStatus.Closed, null, null)));
    }

    [Fact]
    public async Task ChangeStatus_TerminalState_RejectsFurtherChanges()
    {
        var claim = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));
        await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.UnderReview, null, null));
        await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.Withdrawn, null, null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.ChangeStatusAsync(claim.Id,
                new StatusChangeRequest(ClaimStatus.Reported, null, null)));
    }

    [Fact]
    public async Task GetClaims_FiltersByStatusAndMarket()
    {
        await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));
        var claim = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));
        await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.UnderReview, null, null));

        var open = await _service.GetClaimsAsync(null, null, null, null, null, 1, 50);
        var underReview = await _service.GetClaimsAsync(ClaimStatus.UnderReview, null, null, null, null, 1, 50);
        var wrongMarket = await _service.GetClaimsAsync(null, Market.UnitedStates, null, null, null, 1, 50);

        Assert.Equal(2, open.TotalCount);
        Assert.Single(underReview.Items);
        Assert.Equal(0, wrongMarket.TotalCount);
    }

    [Fact]
    public async Task UpdateClaim_TerminalState_Throws()
    {
        var claim = await _service.CreateClaimAsync(ValidRequest(_adjuster.Id));
        await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.UnderReview, null, null));
        await _service.ChangeStatusAsync(claim.Id,
            new StatusChangeRequest(ClaimStatus.Withdrawn, null, null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateClaimAsync(claim.Id,
                new UpdateClaimRequest(Description: "too late")));
    }
}
