using ClaimsWorkbench.Api.Models;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Encodes the claims lifecycle state machine. Adjusters can only move a claim
/// along allowed transitions; terminal states accept no further changes.
/// </summary>
public static class ClaimStatusMachine
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> Allowed =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Reported] = [ClaimStatus.UnderReview, ClaimStatus.Withdrawn],
            [ClaimStatus.UnderReview] = [ClaimStatus.Investigation, ClaimStatus.Rejected, ClaimStatus.Withdrawn],
            [ClaimStatus.Investigation] = [ClaimStatus.EstimatePending, ClaimStatus.Rejected, ClaimStatus.Withdrawn],
            [ClaimStatus.EstimatePending] = [ClaimStatus.Approved, ClaimStatus.Investigation, ClaimStatus.Rejected, ClaimStatus.Withdrawn],
            [ClaimStatus.Approved] = [ClaimStatus.PaymentIssued, ClaimStatus.Closed, ClaimStatus.Investigation],
            [ClaimStatus.PaymentIssued] = [ClaimStatus.Closed],
            [ClaimStatus.Closed] = [],
            [ClaimStatus.Rejected] = [],
            [ClaimStatus.Withdrawn] = [],
        };

    public static IReadOnlyList<ClaimStatus> NextStatuses(ClaimStatus current) =>
        Allowed.TryGetValue(current, out var next) ? next : [];

    public static bool CanTransition(ClaimStatus from, ClaimStatus to) =>
        Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static bool IsTerminal(ClaimStatus status) => NextStatuses(status).Count == 0;

    public static bool IsOpen(ClaimStatus status) => !IsTerminal(status);
}
