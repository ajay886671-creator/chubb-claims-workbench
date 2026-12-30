using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Models;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Data;

public static class DbSeeder
{
    private static readonly Market[] Markets =
        [Market.UnitedKingdom, Market.UnitedStates, Market.Canada,
         Market.Australia, Market.Germany, Market.Singapore];

    private static readonly string[] Currencies = ["GBP", "USD", "CAD", "AUD", "EUR", "SGD"];

    public static async Task SeedAsync(ClaimsDbContext db, IWebHostEnvironment env, CancellationToken ct = default)
    {
        if (await db.Claims.AnyAsync(ct))
            return;

        var adjusters = new[]
        {
            new Adjuster { FullName = "Amara Okafor", Email = "amara.okafor@chubb.example", Phone = "+44 20 7946 0101" },
            new Adjuster { FullName = "Daniel Reyes", Email = "daniel.reyes@chubb.example", Phone = "+1 212 555 0142" },
            new Adjuster { FullName = "Mei Lin Chen", Email = "mei.chen@chubb.example", Phone = "+65 6123 4567" },
            new Adjuster { FullName = "Jonas Weber", Email = "jonas.weber@chubb.example", Phone = "+49 30 901820" },
        };
        db.Adjusters.AddRange(adjusters);
        await db.SaveChangesAsync(ct);

        var claimants = new[]
        {
            new Claimant { FullName = "Oliver Bennett", Email = "oliver.bennett@example.com", Phone = "+44 7700 900123", Address = "14 Kings Road", City = "London", PostalCode = "SW3 4NB", Country = "United Kingdom" },
            new Claimant { FullName = "Sofia Marchetti", Email = "sofia.marchetti@example.com", Phone = "+39 333 1234567", Address = "Via Roma 42", City = "Milan", PostalCode = "20121", Country = "Italy" },
            new Claimant { FullName = "James Whitfield", Email = "j.whitfield@example.com", Phone = "+1 415 555 0199", Address = "88 Market Street", City = "San Francisco", PostalCode = "94105", Country = "United States" },
            new Claimant { FullName = "Priya Nair", Email = "priya.nair@example.com", Phone = "+91 98450 12345", Address = "12 Marine Drive", City = "Mumbai", PostalCode = "400020", Country = "India" },
            new Claimant { FullName = "Liam O'Connor", Email = "liam.oconnor@example.com", Phone = "+353 87 123 4567", Address = "5 Dame Street", City = "Dublin", PostalCode = "D02 X285", Country = "Ireland" },
            new Claimant { FullName = "Hannah Schmidt", Email = "h.schmidt@example.com", Phone = "+49 151 23456789", Address = "Friedrichstrasse 100", City = "Berlin", PostalCode = "10117", Country = "Germany" },
            new Claimant { FullName = "Noah Tremblay", Email = "noah.tremblay@example.com", Phone = "+1 514 555 0166", Address = "200 Rue Sainte-Catherine", City = "Montreal", PostalCode = "H2X 1Z4", Country = "Canada" },
            new Claimant { FullName = "Aisha Rahman", Email = "aisha.rahman@example.com", Phone = "+65 9123 4567", Address = "8 Orchard Road", City = "Singapore", PostalCode = "238877", Country = "Singapore" },
        };
        db.Claimants.AddRange(claimants);
        await db.SaveChangesAsync(ct);

        var policies = new List<Policy>();
        var rng = new Random(42);
        for (var i = 1; i <= 12; i++)
        {
            var marketIdx = i % Markets.Length;
            policies.Add(new Policy
            {
                PolicyNumber = $"PY-{2025 + (i % 2)}-{1000 + i}",
                PolicyType = i % 3 == 0 ? ClaimType.Property : ClaimType.Motor,
                Market = Markets[marketIdx],
                CoverageLimit = 25000m + rng.Next(0, 200) * 1000m,
                Premium = 400m + rng.Next(0, 120) * 10m,
                StartDate = new DateTime(2025, 1, 15).AddDays(i * 7),
                EndDate = new DateTime(2026, 1, 15).AddDays(i * 7)
            });
        }
        db.Policies.AddRange(policies);
        await db.SaveChangesAsync(ct);

        // daysAgo, claimed amount, reserve, approved amount (all in claim currency)
        var claimSpecs = new (string Desc, ClaimType Type, ClaimStatus Status, ClaimPriority Priority,
            int DaysAgo, decimal Claimed, decimal Reserve, decimal Approved)[]
        {
            ("Rear-ended at roundabout on A40", ClaimType.Motor, ClaimStatus.Reported, ClaimPriority.High, 8, 4200m, 3800m, 0m),
            ("Kitchen fire damage — smoke and water", ClaimType.Property, ClaimStatus.Investigation, ClaimPriority.Urgent, 21, 48000m, 35000m, 0m),
            ("Wind damage to roof tiles", ClaimType.Property, ClaimStatus.UnderReview, ClaimPriority.Medium, 5, 12500m, 9000m, 0m),
            ("Hit parked vehicle while reversing", ClaimType.Motor, ClaimStatus.EstimatePending, ClaimPriority.Medium, 12, 6800m, 5200m, 0m),
            ("Burst pipe — upstairs bathroom", ClaimType.Property, ClaimStatus.Approved, ClaimPriority.High, 30, 27500m, 24000m, 22000m),
            ("Side impact collision on highway", ClaimType.Motor, ClaimStatus.PaymentIssued, ClaimPriority.High, 45, 18500m, 16000m, 16000m),
            ("Storm damage to garage door", ClaimType.Property, ClaimStatus.Closed, ClaimPriority.Low, 60, 2400m, 2400m, 2300m),
            ("Total loss — front collision", ClaimType.Motor, ClaimStatus.Closed, ClaimPriority.Medium, 75, 18500m, 18000m, 18000m),
            ("Windshield crack from debris", ClaimType.Motor, ClaimStatus.Reported, ClaimPriority.Low, 2, 450m, 400m, 0m),
            ("Flood damage to ground floor", ClaimType.Property, ClaimStatus.Investigation, ClaimPriority.Urgent, 18, 62000m, 48000m, 0m),
            ("Scratch damage in car park", ClaimType.Motor, ClaimStatus.Rejected, ClaimPriority.Low, 40, 900m, 0m, 0m),
            ("Theft of bicycle from shed", ClaimType.Property, ClaimStatus.Withdrawn, ClaimPriority.Medium, 15, 800m, 0m, 0m),
            ("Multi-vehicle pileup on motorway", ClaimType.Motor, ClaimStatus.UnderReview, ClaimPriority.Urgent, 3, 34000m, 28000m, 0m),
            ("Hail damage to vehicles and roof", ClaimType.Property, ClaimStatus.EstimatePending, ClaimPriority.Medium, 10, 15800m, 14000m, 0m),
            ("Rear bumper damage, third party admitted", ClaimType.Motor, ClaimStatus.Approved, ClaimPriority.Medium, 25, 3200m, 3000m, 2900m),
            ("Electrical fire — consumer unit", ClaimType.Property, ClaimStatus.PaymentIssued, ClaimPriority.High, 50, 41500m, 39000m, 39000m),
            ("Minor dent, no injuries", ClaimType.Motor, ClaimStatus.Reported, ClaimPriority.Low, 1, 1200m, 900m, 0m),
            ("Water ingress through window seals", ClaimType.Property, ClaimStatus.UnderReview, ClaimPriority.Medium, 7, 5400m, 4200m, 0m),
        };

        var now = DateTime.UtcNow;
        var claims = new List<Claim>();
        for (var i = 0; i < claimSpecs.Length; i++)
        {
            var spec = claimSpecs[i];
            var marketIdx = i % Markets.Length;
            var reported = now.AddDays(-spec.DaysAgo).AddHours(-rng.Next(0, 10));
            var loss = reported.AddDays(-rng.Next(1, 20));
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
                Currency = Currencies[marketIdx],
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
            (claims[0], MessageDirection.Outbound, "Please book an inspection for the vehicle on site.", "QuickFix Auto Body"),
            (claims[0], MessageDirection.Inbound, "Inspection booked for Thursday 09:30. Engineer will attend.", "QuickFix Auto Body"),
            (claims[1], MessageDirection.Outbound, "Emergency make-safe completed. Awaiting full scope of works estimate.", "Sentinel Property Repairs"),
            (claims[1], MessageDirection.Inbound, "Scoping survey done — estimate to follow within 5 working days.", "Sentinel Property Repairs"),
            (claims[4], MessageDirection.Outbound, "Approval letter issued. Please proceed to schedule remedial works.", "Harbour Build Ltd"),
            (claims[13], MessageDirection.Inbound, "Drone survey complete. Photos uploaded to claim file.", "MetroGlass Solutions"),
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
            ("police-reference.txt", "Police crime reference number: 24UF112233. Incident logged and reference confirmed."),
            ("repair-estimate.txt", "Independent repair estimate prepared by partner garage. Labour and parts itemised."),
            ("photos-manifest.txt", "Photo manifest: 12 images uploaded covering damage front, rear, and interior."),
        };

        var uploadRoot = Path.Combine(env.ContentRootPath, "uploads");
        var idx = 0;
        foreach (var claim in claims.Where((_, i) => i % 3 == 0).Take(6))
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
