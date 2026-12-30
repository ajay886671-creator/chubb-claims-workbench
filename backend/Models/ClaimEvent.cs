namespace ClaimsWorkbench.Api.Models;

public class ClaimEvent
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public ClaimEventType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public Claim Claim { get; set; } = null!;
}
