using System.ComponentModel.DataAnnotations;
using Chubb.Claims.Api.Domain;

namespace Chubb.Claims.Api.Contracts;

public sealed record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
public sealed record UserDto(Guid Id, string FullName, string Email, string Role, string Market);

public sealed class CreateClaimRequest
{
    [Required] public ClaimType ClaimType { get; init; }
    [Required, StringLength(40, MinimumLength = 3)] public string PolicyNumber { get; init; } = "";
    [Required, StringLength(80)] public string Market { get; init; } = "Malaysia";
    [Required] public DateTime IncidentDate { get; init; }
    [Required, StringLength(160)] public string IncidentLocation { get; init; } = "";
    [Required, StringLength(2000, MinimumLength = 10)] public string Description { get; init; } = "";
    [Range(typeof(decimal), "0.01", "100000000")] public decimal EstimatedLoss { get; init; }
}

public sealed record ClaimListItemDto(
    Guid Id, string ClaimNumber, string ClaimType, string PolicyNumber, string Market,
    string Status, decimal EstimatedLoss, decimal? SettlementAmount, DateTime SubmittedAtUtc,
    string ClaimantName, string? AssignedToName);

public sealed record ClaimDetailDto(
    Guid Id, string ClaimNumber, string ClaimType, string PolicyNumber, string Market,
    DateTime IncidentDateUtc, string IncidentLocation, string Description, decimal EstimatedLoss,
    decimal? SettlementAmount, string Status, DateTime SubmittedAtUtc, DateTime UpdatedAtUtc,
    string ClaimantName, string ClaimantEmail, string? AssignedToName,
    IReadOnlyList<StatusHistoryDto> History,
    IReadOnlyList<InformationRequestDto> InformationRequests,
    IReadOnlyList<AssessmentDto> Assessments);

public sealed record StatusHistoryDto(string? FromStatus, string ToStatus, string ChangedBy, string Notes, DateTime ChangedAtUtc);
public sealed record InformationRequestDto(Guid Id, string RequestText, string RequestedBy, DateTime RequestedAtUtc, string? ResponseText, DateTime? RespondedAtUtc);
public sealed record AssessmentDto(string Decision, decimal SettlementAmount, string Notes, string AssessedBy, DateTime CreatedAtUtc);
public sealed record AssignClaimRequest(Guid? AssignedToUserId);
public sealed record RequestInformationRequest([Required, StringLength(1500, MinimumLength = 5)] string RequestText);
public sealed record RespondInformationRequest([Required, StringLength(2000, MinimumLength = 2)] string ResponseText);
public sealed record ClaimDecisionRequest([Required] string Decision, decimal SettlementAmount, [Required, StringLength(1500)] string Notes);
public sealed record DashboardSummaryDto(
    int TotalClaims, int Submitted, int Assigned, int UnderAssessment, int AwaitingInformation,
    int Approved, int Rejected, decimal OutstandingExposure, decimal ApprovedSettlement,
    IReadOnlyList<OfficerWorkloadDto> OfficerWorkload);
public sealed record OfficerWorkloadDto(Guid OfficerId, string OfficerName, int ActiveClaims);
