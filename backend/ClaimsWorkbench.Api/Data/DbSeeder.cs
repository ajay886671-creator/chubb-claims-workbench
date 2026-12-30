using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Data;

public static class DbSeeder
{
    private static readonly Market[] Markets =
        [Market.Mumbai, Market.Pune, Market.London, Market.NewYork, Market.Dubai, Market.Singapore];

    private static readonly Dictionary<Market, string> MarketCurrency = new()
    {
        [Market.Mumbai] = "INR",
        [Market.Pune] = "INR",
        [Market.London] = "GBP",
        [Market.NewYork] = "USD",
        [Market.Dubai] = "AED",
        [Market.Singapore] = "SGD",
    };

    public static async Task SeedAsync(ClaimsDbContext db, IWebHostEnvironment env, CancellationToken ct = default)
    {
        if (await db.Claims.AnyAsync(ct))
            return;

        var adjusters = new[]
        {
            new Adjuster { FullName = "Aarav Sharma", Email = "aarav.sharma@chubb.example", Phone = "+91 98200 12345" },
            new Adjuster { FullName = "Priya Nair", Email = "priya.nair@chubb.example", Phone = "+91 98450 54321" },
            new Adjuster { FullName = "Rohan Mehta", Email = "rohan.mehta@chubb.example", Phone = "+91 90040 98765" },
            new Adjuster { FullName = "Kavya Reddy", Email = "kavya.reddy@chubb.example", Phone = "+91 98860 11223" },
        };
        db.Adjusters.AddRange(adjusters);
        await db.SaveChangesAsync(ct);

        var claimants = new[]
        {
            new Claimant { FullName = "Rajesh Patel", Email = "rajesh.patel@example.com", Phone = "+91 98110 22334", Address = "12 Linking Road, Bandra West", City = "Mumbai", PostalCode = "400050", Country = "India" },
            new Claimant { FullName = "Sunita Iyer", Email = "sunita.iyer@example.com", Phone = "+91 98840 55667", Address = "45 Anna Salai, T Nagar", City = "Chennai", PostalCode = "600017", Country = "India" },
            new Claimant { FullName = "Vikram Singh", Email = "vikram.singh@example.com", Phone = "+91 98101 77889", Address = "8 Defence Colony", City = "New Delhi", PostalCode = "110024", Country = "India" },
            new Claimant { FullName = "Ananya Bose", Email = "ananya.bose@example.com", Phone = "+91 98310 44556", Address = "23 Park Street", City = "Kolkata", PostalCode = "700016", Country = "India" },
            new Claimant { FullName = "Arjun Nambiar", Email = "arjun.nambiar@example.com", Phone = "+91 98470 66778", Address = "5 MG Road", City = "Bengaluru", PostalCode = "560001", Country = "India" },
            new Claimant { FullName = "Meera Krishnan", Email = "meera.krishnan@example.com", Phone = "+91 98850 88990", Address = "14 Banjara Hills Road No. 12", City = "Hyderabad", PostalCode = "500034", Country = "India" },
        };
        db.Claimants.AddRange(claimants);
        await db.SaveChangesAsync(ct);

        var policies = new List<Policy>();
        var rng = new Random(42);
        for (var i = 1; i <= 8; i++)
        {
            policies.Add(new Policy
            {
                PolicyNumber = $"PY-2025-{1000 + i}",
                PolicyType = i % 3 == 0 ? ClaimType.Property : ClaimType.Motor,
                Market = Markets[i % Markets.Length],
                CoverageLimit = 500000m + rng.Next(0, 20) * 100000m,
                Premium = 12000m + rng.Next(0, 10) * 1000m,
                StartDate = new DateTime(2025, 4, 1).AddDays(i * 15),
                EndDate = new DateTime(2026, 4, 1).AddDays(i * 15)
            });
        }
        db.Policies.AddRange(policies);
        await db.SaveChangesAsync(ct);

        // daysAgo, claimed, reserve, approved (INR)
        var claimSpecs = new (string Desc, ClaimType Type, ClaimStatus Status, ClaimPriority Priority,
            int DaysAgo, decimal Claimed, decimal Reserve, decimal Approved)[]
        {
            ("Rear-ended at roundabout on the motorway", ClaimType.Motor, ClaimStatus.Reported, ClaimPriority.High, 3, 85000m, 72000m, 0m),
            ("Kitchen fire — smoke and water damage", ClaimType.Property, ClaimStatus.Investigation, ClaimPriority.Urgent, 16, 425000m, 310000m, 0m),
            ("Water seepage through bedroom ceiling", ClaimType.Property, ClaimStatus.UnderReview, ClaimPriority.Medium, 6, 68000m, 52000m, 0m),
            ("Hit parked car while reversing", ClaimType.Motor, ClaimStatus.EstimatePending, ClaimPriority.Medium, 11, 54000m, 41000m, 0m),
            ("Burst pipeline — first floor bathroom", ClaimType.Property, ClaimStatus.Approved, ClaimPriority.High, 24, 195000m, 168000m, 155000m),
            ("Side collision on airport expressway", ClaimType.Motor, ClaimStatus.PaymentIssued, ClaimPriority.High, 38, 142000m, 128000m, 128000m),
            ("Hail damage to parked vehicles", ClaimType.Property, ClaimStatus.Closed, ClaimPriority.Low, 55, 38000m, 36000m, 35000m),
            ("Scratch damage in mall parking lot", ClaimType.Motor, ClaimStatus.Rejected, ClaimPriority.Low, 32, 15000m, 0m, 0m),
            ("Windshield crack from debris on the highway", ClaimType.Motor, ClaimStatus.Reported, ClaimPriority.Low, 1, 8000m, 6500m, 0m),
            ("Theft of laptop and documents from car", ClaimType.Property, ClaimStatus.Withdrawn, ClaimPriority.Medium, 14, 95000m, 0m, 0m),
        };

        var now = DateTime.UtcNow;
        var claims = new List<Claim>();
        for (var i = 0; i < claimSpecs.Length; i++)
        {
            var spec = claimSpecs[i];
            var marketIdx = i % Markets.Length;
            var reported = now.AddDays(-spec.DaysAgo).AddHours(-rng.Next(0, 10));
            var loss = reported.AddDays(-rng.Next(1, 15));
            var isTerminal = !ClaimStatusMachine.IsOpen(spec.Status);
            var isDead = spec.Status is ClaimStatus.Rejected or ClaimStatus.Withdrawn;

            var claim = new Claim
            {
                ClaimNumber = $"CLM-{now.Year}-{1000 + i + 1}",
                ClaimType = spec.Type,
                Status = spec.Status,
                Priority = spec.Priority,
                Description = spec.Desc,
                LossDate = loss,
                ReportedDate = reported,
                ClaimAmount = spec.Claimed,
                ReserveAmount = isDead ? null : spec.Reserve,
                ApprovedAmount = spec.Approved > 0 ? spec.Approved : null,
                Currency = MarketCurrency[Markets[marketIdx]],
                Market = Markets[marketIdx],
                Claimant = claimants[i % claimants.Length],
                Policy = policies[(i * 2) % policies.Count],
                AssignedAdjuster = adjusters[i % adjusters.Length],
                CreatedAt = reported,
                UpdatedAt = now.AddHours(-rng.Next(1, 72)),
                ClosedAt = isTerminal ? now.AddDays(-rng.Next(0, Math.Max(1, spec.DaysAgo / 2))) : null
            };

            claim.Events.Add(new ClaimEvent
            {
                Type = ClaimEventType.Created,
                Description = $"Claim {claim.ClaimNumber} reported via digital intake.",
                Actor = "System",
                OccurredAt = reported
            });
            if (spec.Status != ClaimStatus.Reported)
            {
                claim.Events.Add(new ClaimEvent
                {
                    Type = ClaimEventType.StatusChange,
                    Description = $"Status changed Reported → {spec.Status}.",
                    Actor = claim.AssignedAdjuster.FullName,
                    OccurredAt = reported.AddDays(1)
                });
            }
            if (spec.Status is ClaimStatus.Approved or ClaimStatus.PaymentIssued or ClaimStatus.Closed)
            {
                claim.Events.Add(new ClaimEvent
                {
                    Type = ClaimEventType.Note,
                    Description = "Coverage confirmed and reserve reviewed with team lead.",
                    Actor = claim.AssignedAdjuster.FullName,
                    OccurredAt = reported.AddDays(3)
                });
            }

            claims.Add(claim);
        }
        db.Claims.AddRange(claims);
        await db.SaveChangesAsync(ct);

        var messages = new[]
        {
            (claims[0], MessageDirection.Outbound, "Please book an inspection for the vehicle at the workshop.", "QuickFix Auto Body"),
            (claims[0], MessageDirection.Inbound, "Inspection booked for Thursday 10:00 AM. Engineer will attend.", "QuickFix Auto Body"),
            (claims[1], MessageDirection.Outbound, "Emergency make-safe completed. Awaiting scope of works estimate.", "Sentinel Property Repairs"),
            (claims[1], MessageDirection.Inbound, "Scoping survey done — estimate to follow within 5 working days.", "Sentinel Property Repairs"),
            (claims[4], MessageDirection.Outbound, "Approval letter issued. Please proceed with remedial works.", "Harbour Build Ltd"),
            (claims[5], MessageDirection.Inbound, "Final invoice shared. Payment will be processed this week.", "QuickFix Auto Body"),
        };
        foreach (var (claim, dir, body, company) in messages)
        {
            claim.Messages.Add(new RepairerMessage
            {
                Direction = dir,
                AuthorName = dir == MessageDirection.Inbound ? company : claim.AssignedAdjuster.FullName,
                RepairerCompany = company,
                Body = body,
                SentAt = claim.ReportedDate.AddDays(2)
            });
        }

        await SeedDocumentsAsync(db, env, claims, ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedDocumentsAsync(ClaimsDbContext db, IWebHostEnvironment env,
        List<Claim> claims, CancellationToken ct)
    {
        var samples = new[]
        {
            ("FNOL-report.txt", "First Notice of Loss — policyholder report. Loss occurred as described; photos attached separately."),
            ("police-reference.txt", "Police complaint reference: M.West/2026/1122. Incident logged and reference confirmed."),
            ("repair-estimate.txt", "Independent repair estimate prepared by partner garage. Labour and parts itemised."),
            ("photos-manifest.txt", "Photo manifest: 9 images uploaded covering damage front, rear, and interior."),
        };

        var uploadRoot = Path.Combine(env.ContentRootPath, "uploads");
        var idx = 0;
        foreach (var claim in claims.Where((_, i) => i % 2 == 0).Take(5))
        {
            var (fileName, content) = samples[idx % samples.Length];
            idx++;
            var dir = Path.Combine(uploadRoot, claim.Id.ToString());
            Directory.CreateDirectory(dir);
            var storedName = $"{Guid.NewGuid():N}.txt";
            await File.WriteAllTextAsync(Path.Combine(dir, storedName), content, ct);

            db.ClaimDocuments.Add(new ClaimDocument
            {
                ClaimId = claim.Id,
                FileName = fileName,
                StoredFileName = Path.Combine(claim.Id.ToString(), storedName),
                ContentType = "text/plain",
                SizeBytes = content.Length,
                UploadedBy = claim.AssignedAdjuster.FullName,
                UploadedAt = claim.ReportedDate.AddDays(1)
            });
        }
    }
}
