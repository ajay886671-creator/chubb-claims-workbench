namespace ClaimsWorkbench.Api.Models;

public enum ClaimType
{
    Motor,
    Property
}

public enum ClaimStatus
{
    Reported,
    UnderReview,
    Investigation,
    EstimatePending,
    Approved,
    PaymentIssued,
    Closed,
    Rejected,
    Withdrawn
}

public enum ClaimPriority
{
    Low,
    Medium,
    High,
    Urgent
}

public enum Market
{
    UnitedKingdom,
    UnitedStates,
    Canada,
    Australia,
    Germany,
    Singapore
}

public enum ClaimEventType
{
    Created,
    StatusChange,
    Note,
    AssignmentChange
}

public enum MessageDirection
{
    Inbound,
    Outbound
}
