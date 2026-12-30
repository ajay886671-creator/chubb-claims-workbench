using ClaimsWorkbench.Api.Models;

namespace ClaimsWorkbench.Api.Dtos;

public record NewClaimantRequest(
    string FullName,
    string Email,
    string? Phone,
    string? Address,
    string? City,
    string? PostalCode,
    string Country);

public record NewPolicyRequest(
    string PolicyNumber,
    ClaimType PolicyType,
    Market Market,
    decimal CoverageLimit,
    decimal Premium,
    DateTime StartDate,
    DateTime EndDate);

public record CreateClaimRequest(
    ClaimType ClaimType,
    ClaimPriority Priority,
    string Description,
    DateTime LossDate,
    DateTime? ReportedDate,
    decimal ClaimAmount,
    decimal? ReserveAmount,
    string Currency,
    Market Market,
    int AssignedAdjusterId,
    NewClaimantRequest Claimant,
    NewPolicyRequest Policy);

public record UpdateClaimRequest(
    string? Description = null,
    ClaimPriority? Priority = null,
    decimal? ClaimAmount = null,
    decimal? ReserveAmount = null,
    decimal? ApprovedAmount = null,
    int? AssignedAdjusterId = null,
    int? ClaimantId = null,
    int? PolicyId = null);

public record StatusChangeRequest(
    ClaimStatus TargetStatus,
    string? Note,
    string? Actor);

public record AddNoteRequest(string Note, string? Actor);

public record AddMessageRequest(
    string Body,
    string? AuthorName,
    string? RepairerCompany,
    MessageDirection Direction);

public record DashboardDto(
    int TotalClaims,
    int OpenClaims,
    int ClosedClaims,
    decimal OutstandingLiability,
    decimal TotalClaimedAmount,
    decimal TotalApprovedAmount,
    string BaseCurrency,
    int HighPriorityOpen,
    double AverageDaysOpen,
    IReadOnlyList<StatusCountDto> ClaimsByStatus,
    IReadOnlyList<MarketCountDto> ClaimsByMarket,
    IReadOnlyList<TypeCountDto> ClaimsByType);

public record StatusCountDto(ClaimStatus Status, int Count);
public record MarketCountDto(Market Market, int Count);
public record TypeCountDto(ClaimType ClaimType, int Count);

public record LookupsDto(
    IReadOnlyList<string> Markets,
    IReadOnlyList<string> ClaimTypes,
    IReadOnlyList<string> ClaimStatuses,
    IReadOnlyDictionary<string, IReadOnlyList<string>> AllowedTransitions,
    IReadOnlyList<string> Priorities,
    IReadOnlyList<AdjusterDto> Adjusters,
    IReadOnlyList<ClaimantDto> Claimants,
    IReadOnlyList<PolicyDto> Policies);
