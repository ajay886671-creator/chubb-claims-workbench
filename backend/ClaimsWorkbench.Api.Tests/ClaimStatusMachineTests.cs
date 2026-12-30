using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;

namespace ClaimsWorkbench.Api.Tests;

public class ClaimStatusMachineTests
{
    [Theory]
    [InlineData(ClaimStatus.Reported, ClaimStatus.UnderReview, true)]
    [InlineData(ClaimStatus.Reported, ClaimStatus.Investigation, false)]
    [InlineData(ClaimStatus.Reported, ClaimStatus.Closed, false)]
    [InlineData(ClaimStatus.EstimatePending, ClaimStatus.Approved, true)]
    [InlineData(ClaimStatus.EstimatePending, ClaimStatus.PaymentIssued, false)]
    [InlineData(ClaimStatus.Approved, ClaimStatus.PaymentIssued, true)]
    [InlineData(ClaimStatus.PaymentIssued, ClaimStatus.Closed, true)]
    [InlineData(ClaimStatus.Investigation, ClaimStatus.Rejected, true)]
    [InlineData(ClaimStatus.UnderReview, ClaimStatus.Withdrawn, true)]
    public void CanTransition_RespectsLifecycle(ClaimStatus from, ClaimStatus to, bool expected)
    {
        Assert.Equal(expected, ClaimStatusMachine.CanTransition(from, to));
    }

    [Theory]
    [InlineData(ClaimStatus.Closed)]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Withdrawn)]
    public void TerminalStates_HaveNoNextStatuses(ClaimStatus status)
    {
        Assert.True(ClaimStatusMachine.IsTerminal(status));
        Assert.Empty(ClaimStatusMachine.NextStatuses(status));
        Assert.False(ClaimStatusMachine.IsOpen(status));
    }

    [Fact]
    public void OpenStates_AreNotTerminal()
    {
        Assert.False(ClaimStatusMachine.IsTerminal(ClaimStatus.Reported));
        Assert.True(ClaimStatusMachine.IsOpen(ClaimStatus.Reported));
    }

    [Fact]
    public void Reported_CanOnlyGoToUnderReviewOrWithdrawn()
    {
        var next = ClaimStatusMachine.NextStatuses(ClaimStatus.Reported);
        Assert.Equal(2, next.Count);
        Assert.Contains(ClaimStatus.UnderReview, next);
        Assert.Contains(ClaimStatus.Withdrawn, next);
    }
}
