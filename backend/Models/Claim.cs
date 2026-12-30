namespace ClaimsWorkbench.Api.Models;

public class Claim
{
    public int Id { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public ClaimType ClaimType { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Reported;
    public ClaimPriority Priority { get; set; } = ClaimPriority.Medium;
    public string Description { get; set; } = string.Empty;
    public DateTime LossDate { get; set; }
    public DateTime ReportedDate { get; set; }
    public decimal ClaimAmount { get; set; }
    public decimal? ReserveAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public string Currency { get; set; } = "GBP";
    public Market Market { get; set; }

    public int ClaimantId { get; set; }
    public int PolicyId { get; set; }
    public int AssignedAdjusterId { get; set; }

    public Claimant Claimant { get; set; } = null!;
    public Policy Policy { get; set; } = null!;
    public Adjuster AssignedAdjuster { get; set; } = null!;

    public ICollection<ClaimEvent> Events { get; set; } = new List<ClaimEvent>();
    public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
    public ICollection<RepairerMessage> Messages { get; set; } = new List<RepairerMessage>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
}
