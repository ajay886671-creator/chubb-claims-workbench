namespace ClaimsWorkbench.Api.Models;

public class Policy
{
    public int Id { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public ClaimType PolicyType { get; set; }
    public Market Market { get; set; }
    public decimal CoverageLimit { get; set; }
    public decimal Premium { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public ICollection<Claim> Claims { get; set; } = new List<Claim>();
}
