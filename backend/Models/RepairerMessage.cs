namespace ClaimsWorkbench.Api.Models;

public class RepairerMessage
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public MessageDirection Direction { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? RepairerCompany { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public Claim Claim { get; set; } = null!;
}
