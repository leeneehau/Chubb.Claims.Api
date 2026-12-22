namespace Chubb.Claims.Api.Domain;

public static class Roles
{
    public const string Claimant = "Claimant";
    public const string ClaimsOfficer = "ClaimsOfficer";
    public const string Manager = "Manager";
    public const string Staff = ClaimsOfficer + "," + Manager;
}

public enum ClaimType { Motor, Property }
public enum ClaimStatus { Submitted, Assigned, UnderAssessment, AwaitingInformation, Approved, Rejected }

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Claimant;
    public string Market { get; set; } = "Malaysia";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Claim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ClaimNumber { get; set; } = "";
    public Guid ClaimantId { get; set; }
    public AppUser? Claimant { get; set; }
    public Guid? AssignedToId { get; set; }
    public AppUser? AssignedTo { get; set; }
    public ClaimType ClaimType { get; set; }
    public string PolicyNumber { get; set; } = "";
    public string Market { get; set; } = "Malaysia";
    public DateTime IncidentDateUtc { get; set; }
    public string IncidentLocation { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal EstimatedLoss { get; set; }
    public decimal? SettlementAmount { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    public ICollection<ClaimStatusHistory> StatusHistory { get; set; } = new List<ClaimStatusHistory>();
    public ICollection<ClaimInformationRequest> InformationRequests { get; set; } = new List<ClaimInformationRequest>();
    public ICollection<ClaimAssessment> Assessments { get; set; } = new List<ClaimAssessment>();
}

public sealed class ClaimStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = "";
    public Guid ChangedById { get; set; }
    public AppUser? ChangedBy { get; set; }
    public string Notes { get; set; } = "";
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ClaimInformationRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public Guid RequestedById { get; set; }
    public AppUser? RequestedBy { get; set; }
    public string RequestText { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ResponseText { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
}

public sealed class ClaimAssessment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Claim? Claim { get; set; }
    public Guid AssessedById { get; set; }
    public AppUser? AssessedBy { get; set; }
    public string Decision { get; set; } = "";
    public decimal SettlementAmount { get; set; }
    public string Notes { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}
