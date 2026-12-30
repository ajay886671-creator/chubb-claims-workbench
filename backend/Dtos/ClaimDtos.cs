using ClaimsWorkbench.Api.Models;

namespace ClaimsWorkbench.Api.Dtos;

public record ClaimListItemDto(
    int Id,
    string ClaimNumber,
    ClaimType ClaimType,
    ClaimStatus Status,
    ClaimPriority Priority,
    Market Market,
    string ClaimantName,
    string PolicyNumber,
    decimal ClaimAmount,
    decimal? ReserveAmount,
    string Currency,
    DateTime LossDate,
    DateTime ReportedDate,
    int DaysOpen,
    string AdjusterName);

public record ClaimantDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string? Address,
    string? City,
    string? PostalCode,
    string Country);

public record PolicyDto(
    int Id,
    string PolicyNumber,
    ClaimType PolicyType,
    Market Market,
    decimal CoverageLimit,
    decimal Premium,
    DateTime StartDate,
    DateTime EndDate);

public record AdjusterDto(int Id, string FullName, string Email, string? Phone);

public record ClaimEventDto(int Id, ClaimEventType Type, string Description, string Actor, DateTime OccurredAt);

public record ClaimDocumentDto(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string UploadedBy,
    DateTime UploadedAt,
    string DownloadUrl);

public record RepairerMessageDto(
    int Id,
    MessageDirection Direction,
    string AuthorName,
    string? RepairerCompany,
    string Body,
    DateTime SentAt);

public record ClaimDetailDto(
    int Id,
    string ClaimNumber,
    ClaimType ClaimType,
    ClaimStatus Status,
    IReadOnlyList<ClaimStatus> AllowedNextStatuses,
    ClaimPriority Priority,
    string Description,
    DateTime LossDate,
    DateTime ReportedDate,
    decimal ClaimAmount,
    decimal? ReserveAmount,
    decimal? ApprovedAmount,
    string Currency,
    Market Market,
    int DaysOpen,
    ClaimantDto Claimant,
    PolicyDto Policy,
    AdjusterDto Adjuster,
    IReadOnlyList<ClaimEventDto> Events,
    IReadOnlyList<ClaimDocumentDto> Documents,
    IReadOnlyList<RepairerMessageDto> Messages,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ClosedAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
