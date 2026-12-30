namespace ClaimsWorkbench.Api.Models;

public class Adjuster
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }

    public ICollection<Claim> AssignedClaims { get; set; } = new List<Claim>();
}
