using ClaimsWorkbench.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Data;

public class ClaimsDbContext : DbContext
{
    public ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : base(options) { }

    public DbSet<Adjuster> Adjusters => Set<Adjuster>();
    public DbSet<Claimant> Claimants => Set<Claimant>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<RepairerMessage> RepairerMessages => Set<RepairerMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(e =>
        {
            e.HasIndex(c => c.ClaimNumber).IsUnique();
            e.Property(c => c.ClaimAmount).HasPrecision(18, 2);
            e.Property(c => c.ReserveAmount).HasPrecision(18, 2);
            e.Property(c => c.ApprovedAmount).HasPrecision(18, 2);
            e.HasOne(c => c.Claimant).WithMany(c => c.Claims).HasForeignKey(c => c.ClaimantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Policy).WithMany(p => p.Claims).HasForeignKey(c => c.PolicyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.AssignedAdjuster).WithMany(a => a.AssignedClaims).HasForeignKey(c => c.AssignedAdjusterId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Policy>(e =>
        {
            e.HasIndex(p => p.PolicyNumber).IsUnique();
            e.Property(p => p.CoverageLimit).HasPrecision(18, 2);
            e.Property(p => p.Premium).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ClaimEvent>(e =>
        {
            e.HasIndex(ev => ev.ClaimId);
        });

        modelBuilder.Entity<ClaimDocument>(e =>
        {
            e.HasIndex(d => d.ClaimId);
        });

        modelBuilder.Entity<RepairerMessage>(e =>
        {
            e.HasIndex(m => m.ClaimId);
        });
    }
}
