using Chubb.Claims.Api.Domain;
using Chubb.Claims.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Chubb.Claims.Api.Data;

public static class SeedData
{
    public static async Task InitialiseAsync(ClaimsDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Users.AnyAsync()) return;

        var claimant = new AppUser { FullName = "Alex Tan", Email = "claimant@demo.com", Role = Roles.Claimant, PasswordHash = PasswordUtility.Hash("Passw0rd!") };
        var officer = new AppUser { FullName = "Sarah Lim", Email = "officer@demo.com", Role = Roles.ClaimsOfficer, PasswordHash = PasswordUtility.Hash("Passw0rd!") };
        var manager = new AppUser { FullName = "Daniel Wong", Email = "manager@demo.com", Role = Roles.Manager, PasswordHash = PasswordUtility.Hash("Passw0rd!") };
        db.Users.AddRange(claimant, officer, manager);

        var submitted = new Claim
        {
            ClaimNumber = $"CLM-{DateTime.UtcNow:yyyyMMdd}-0001", Claimant = claimant, ClaimType = ClaimType.Motor,
            PolicyNumber = "MTR-100200", Market = "Malaysia", IncidentDateUtc = DateTime.UtcNow.AddDays(-3),
            IncidentLocation = "Petaling Jaya, Selangor", Description = "Rear-end collision at a traffic light. The rear bumper and boot panel are damaged.",
            EstimatedLoss = 4200m, Status = ClaimStatus.Submitted
        };
        submitted.StatusHistory.Add(new ClaimStatusHistory { FromStatus = null, ToStatus = ClaimStatus.Submitted.ToString(), ChangedBy = claimant, Notes = "Claim submitted by claimant." });
        var assigned = new Claim
        {
            ClaimNumber = $"CLM-{DateTime.UtcNow:yyyyMMdd}-0002", Claimant = claimant, AssignedTo = officer, ClaimType = ClaimType.Property,
            PolicyNumber = "PRP-800450", Market = "Malaysia", IncidentDateUtc = DateTime.UtcNow.AddDays(-7),
            IncidentLocation = "Subang Jaya, Selangor", Description = "Water leak damaged kitchen cabinets and part of the flooring.",
            EstimatedLoss = 12500m, Status = ClaimStatus.UnderAssessment
        };
        assigned.StatusHistory.Add(new ClaimStatusHistory { FromStatus = "Submitted", ToStatus = "Assigned", ChangedBy = officer, Notes = "Assigned to Sarah Lim." });
        assigned.StatusHistory.Add(new ClaimStatusHistory { FromStatus = "Assigned", ToStatus = "UnderAssessment", ChangedBy = officer, Notes = "Initial review started." });
        db.Claims.AddRange(submitted, assigned);
        await db.SaveChangesAsync();
    }
}
