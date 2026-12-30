namespace ClaimsWorkbench.Api.Models;

public class ClaimDocument
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Claim Claim { get; set; } = null!;
}
