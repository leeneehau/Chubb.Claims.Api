using Chubb.Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Chubb.Claims.Api.Data;

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimStatusHistory> ClaimStatusHistory => Set<ClaimStatusHistory>();
    public DbSet<ClaimInformationRequest> ClaimInformationRequests => Set<ClaimInformationRequest>();
    public DbSet<ClaimAssessment> ClaimAssessments => Set<ClaimAssessment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Claim>().HasIndex(x => x.ClaimNumber).IsUnique();
        modelBuilder.Entity<Claim>().HasIndex(x => new { x.Status, x.SubmittedAtUtc });
        modelBuilder.Entity<Claim>().Property(x => x.EstimatedLoss).HasPrecision(18, 2);
        modelBuilder.Entity<Claim>().Property(x => x.SettlementAmount).HasPrecision(18, 2);
        modelBuilder.Entity<Claim>().Property(x => x.ClaimType).HasConversion<string>();
        modelBuilder.Entity<Claim>().Property(x => x.Status).HasConversion<string>();
        modelBuilder.Entity<Claim>().HasOne(x => x.Claimant).WithMany().HasForeignKey(x => x.ClaimantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Claim>().HasOne(x => x.AssignedTo).WithMany().HasForeignKey(x => x.AssignedToId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClaimStatusHistory>().HasOne(x => x.ChangedBy).WithMany().HasForeignKey(x => x.ChangedById).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClaimInformationRequest>().HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedById).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClaimAssessment>().Property(x => x.SettlementAmount).HasPrecision(18, 2);
        modelBuilder.Entity<ClaimAssessment>().HasOne(x => x.AssessedBy).WithMany().HasForeignKey(x => x.AssessedById).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<OutboxMessage>().HasIndex(x => new { x.ProcessedAtUtc, x.OccurredAtUtc });
    }
}
