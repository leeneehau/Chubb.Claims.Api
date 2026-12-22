using System.Security.Claims;
using System.Text.Json;
using Chubb.Claims.Api.Contracts;
using Chubb.Claims.Api.Data;
using Chubb.Claims.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InsuranceClaim = Chubb.Claims.Api.Domain.Claim;

namespace Chubb.Claims.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize]
public sealed class ClaimsController(ClaimsDbContext db) : ControllerBase
{
    private IQueryable<InsuranceClaim> ListQuery() => db.Claims.AsNoTracking()
        .Include(x => x.Claimant).Include(x => x.AssignedTo);

    private IQueryable<InsuranceClaim> GetDetailQuery() => db.Claims.AsNoTracking()
        .Include(x => x.Claimant).Include(x => x.AssignedTo)
        .Include(x => x.StatusHistory).ThenInclude(x => x.ChangedBy)
        .Include(x => x.InformationRequests).ThenInclude(x => x.RequestedBy)
        .Include(x => x.Assessments).ThenInclude(x => x.AssessedBy);

    private static ClaimListItemDto MapList(InsuranceClaim x) => new(
        x.Id, x.ClaimNumber, x.ClaimType.ToString(), x.PolicyNumber, x.Market, x.Status.ToString(),
        x.EstimatedLoss, x.SettlementAmount, x.SubmittedAtUtc, x.Claimant?.FullName ?? "Unknown", x.AssignedTo?.FullName);

    private static ClaimDetailDto MapDetail(InsuranceClaim x) => new(
        x.Id, x.ClaimNumber, x.ClaimType.ToString(), x.PolicyNumber, x.Market, x.IncidentDateUtc,
        x.IncidentLocation, x.Description, x.EstimatedLoss, x.SettlementAmount, x.Status.ToString(),
        x.SubmittedAtUtc, x.UpdatedAtUtc, x.Claimant?.FullName ?? "Unknown", x.Claimant?.Email ?? "",
        x.AssignedTo?.FullName,
        x.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => new StatusHistoryDto(h.FromStatus, h.ToStatus, h.ChangedBy?.FullName ?? "System", h.Notes, h.ChangedAtUtc)).ToList(),
        x.InformationRequests.OrderBy(h => h.RequestedAtUtc).Select(h => new InformationRequestDto(h.Id, h.RequestText, h.RequestedBy?.FullName ?? "Staff", h.RequestedAtUtc, h.ResponseText, h.RespondedAtUtc)).ToList(),
        x.Assessments.OrderBy(h => h.CreatedAtUtc).Select(h => new AssessmentDto(h.Decision, h.SettlementAmount, h.Notes, h.AssessedBy?.FullName ?? "Staff", h.CreatedAtUtc)).ToList());

    private void AddHistory(InsuranceClaim claim, ClaimStatus previous, Guid actorId, string notes) =>
        db.ClaimStatusHistory.Add(new ClaimStatusHistory { ClaimId = claim.Id, FromStatus = previous.ToString(), ToStatus = claim.Status.ToString(), ChangedById = actorId, Notes = notes });

    private void AddOutbox(string eventType, object payload) => db.OutboxMessages.Add(new OutboxMessage
    {
        EventType = eventType,
        Payload = JsonSerializer.Serialize(payload),
        OccurredAtUtc = DateTime.UtcNow
    });

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static bool IsTerminal(ClaimStatus status) => status is ClaimStatus.Approved or ClaimStatus.Rejected;

    [HttpPost]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<ActionResult<ClaimDetailDto>> Create(CreateClaimRequest request)
    {
        var userId = CurrentUserId();
        if (request.IncidentDate.Date > DateTime.UtcNow.Date)
            return BadRequest(new { message = "Incident date cannot be in the future." });

        var claimSuffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var claim = new InsuranceClaim
        {
            ClaimNumber = $"CLM-{DateTime.UtcNow:yyyyMMdd}-{claimSuffix}",
            ClaimantId = userId,
            ClaimType = request.ClaimType,
            PolicyNumber = request.PolicyNumber.Trim(),
            Market = request.Market.Trim(),
            IncidentDateUtc = DateTime.SpecifyKind(request.IncidentDate, DateTimeKind.Utc),
            IncidentLocation = request.IncidentLocation.Trim(),
            Description = request.Description.Trim(),
            EstimatedLoss = request.EstimatedLoss,
            Status = ClaimStatus.Submitted
        };
        claim.StatusHistory.Add(new ClaimStatusHistory
        {
            FromStatus = null, ToStatus = ClaimStatus.Submitted.ToString(), ChangedById = userId,
            Notes = "Claim submitted by claimant."
        });
        AddOutbox("ClaimSubmitted", new { claim.Id, claim.ClaimNumber, claim.ClaimType, claim.Market, claim.EstimatedLoss });
        db.Claims.Add(claim);
        await db.SaveChangesAsync();

        var result = await GetDetailQuery().SingleAsync(x => x.Id == claim.Id);
        return CreatedAtAction(nameof(GetById), new { id = claim.Id }, MapDetail(result));
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<ActionResult<IReadOnlyList<ClaimListItemDto>>> Mine()
    {
        var userId = CurrentUserId();
        var claims = await ListQuery().Where(x => x.ClaimantId == userId)
            .OrderByDescending(x => x.SubmittedAtUtc).ToListAsync();
        return Ok(claims.Select(MapList).ToList());
    }

    [HttpGet]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IReadOnlyList<ClaimListItemDto>>> List([FromQuery] string? status, [FromQuery] bool assignedToMe = false)
    {
        var query = ListQuery();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ClaimStatus>(status, true, out var parsed))
            query = query.Where(x => x.Status == parsed);
        else if (!string.IsNullOrWhiteSpace(status))
            return BadRequest(new { message = "Unknown claim status." });
        if (assignedToMe) query = query.Where(x => x.AssignedToId == CurrentUserId());
        var claims = await query.OrderByDescending(x => x.SubmittedAtUtc).Take(250).ToListAsync();
        return Ok(claims.Select(MapList).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClaimDetailDto>> GetById(Guid id)
    {
        var claim = await GetDetailQuery().SingleOrDefaultAsync(x => x.Id == id);
        if (claim is null) return NotFound();
        if (User.IsInRole(Roles.Claimant) && claim.ClaimantId != CurrentUserId()) return Forbid();
        return Ok(MapDetail(claim));
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Assign(Guid id, AssignClaimRequest request)
    {
        var claim = await db.Claims.SingleOrDefaultAsync(x => x.Id == id);
        if (claim is null) return NotFound();
        if (IsTerminal(claim.Status)) return Conflict(new { message = "A closed claim cannot be reassigned." });

        var actorId = CurrentUserId();
        var targetId = request.AssignedToUserId;
        if (User.IsInRole(Roles.ClaimsOfficer))
        {
            if (targetId.HasValue && targetId.Value != actorId) return Forbid();
            targetId = actorId;
        }
        if (!targetId.HasValue) return BadRequest(new { message = "A target claims officer is required for a manager assignment." });
        var target = await db.Users.SingleOrDefaultAsync(x => x.Id == targetId.Value && x.Role == Roles.ClaimsOfficer);
        if (target is null) return BadRequest(new { message = "The selected user is not an active claims officer." });

        var previous = claim.Status;
        claim.AssignedToId = target.Id;
        if (claim.Status == ClaimStatus.Submitted) claim.Status = ClaimStatus.Assigned;
        claim.UpdatedAtUtc = DateTime.UtcNow;
        db.ClaimStatusHistory.Add(new ClaimStatusHistory
        {
            ClaimId = claim.Id, FromStatus = previous.ToString(), ToStatus = claim.Status.ToString(),
            ChangedById = actorId, Notes = $"Assigned to {target.FullName}."
        });
        AddOutbox("ClaimAssigned", new { claim.Id, claim.ClaimNumber, AssignedToId = target.Id, AssignedTo = target.FullName });
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/request-information")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> RequestInformation(Guid id, RequestInformationRequest request)
    {
        var claim = await db.Claims.SingleOrDefaultAsync(x => x.Id == id);
        if (claim is null) return NotFound();
        if (claim.Status is ClaimStatus.Approved or ClaimStatus.Rejected or ClaimStatus.AwaitingInformation)
            return Conflict(new { message = "The claim cannot accept another information request in its current status." });

        var actorId = CurrentUserId();
        var previous = claim.Status;
        claim.Status = ClaimStatus.AwaitingInformation;
        claim.UpdatedAtUtc = DateTime.UtcNow;
        db.ClaimInformationRequests.Add(new ClaimInformationRequest { ClaimId = id, RequestedById = actorId, RequestText = request.RequestText.Trim() });
        AddHistory(claim, previous, actorId, "Additional information requested from claimant.");
        AddOutbox("ClaimInformationRequested", new { claim.Id, claim.ClaimNumber, request.RequestText });
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/respond-information")]
    [Authorize(Roles = Roles.Claimant)]
    public async Task<IActionResult> RespondInformation(Guid id, RespondInformationRequest request)
    {
        var claim = await db.Claims.Include(x => x.InformationRequests).SingleOrDefaultAsync(x => x.Id == id);
        if (claim is null) return NotFound();
        if (claim.ClaimantId != CurrentUserId()) return Forbid();
        if (claim.Status != ClaimStatus.AwaitingInformation) return Conflict(new { message = "This claim is not awaiting information." });

        var openRequest = claim.InformationRequests.Where(x => x.RespondedAtUtc == null).OrderByDescending(x => x.RequestedAtUtc).FirstOrDefault();
        if (openRequest is null) return Conflict(new { message = "No open information request was found." });
        openRequest.ResponseText = request.ResponseText.Trim();
        openRequest.RespondedAtUtc = DateTime.UtcNow;
        var previous = claim.Status;
        claim.Status = ClaimStatus.UnderAssessment;
        claim.UpdatedAtUtc = DateTime.UtcNow;
        AddHistory(claim, previous, CurrentUserId(), "Claimant provided the requested information.");
        AddOutbox("ClaimInformationProvided", new { claim.Id, claim.ClaimNumber, InformationRequestId = openRequest.Id });
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/decision")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Decide(Guid id, ClaimDecisionRequest request)
    {
        var claim = await db.Claims.SingleOrDefaultAsync(x => x.Id == id);
        if (claim is null) return NotFound();
        if (claim.Status is not (ClaimStatus.Assigned or ClaimStatus.UnderAssessment))
            return Conflict(new { message = "Only assigned or assessed claims can receive a decision." });

        var decision = request.Decision.Trim().ToLowerInvariant();
        if (decision is not ("approved" or "rejected")) return BadRequest(new { message = "Decision must be Approved or Rejected." });
        if (decision == "approved" && (request.SettlementAmount <= 0 || request.SettlementAmount > claim.EstimatedLoss))
            return BadRequest(new { message = "Approved settlement must be greater than zero and no more than the estimated loss." });

        var actorId = CurrentUserId();
        var previous = claim.Status;
        claim.Status = decision == "approved" ? ClaimStatus.Approved : ClaimStatus.Rejected;
        claim.SettlementAmount = decision == "approved" ? request.SettlementAmount : 0m;
        claim.ClosedAtUtc = DateTime.UtcNow;
        claim.UpdatedAtUtc = DateTime.UtcNow;
        db.ClaimAssessments.Add(new ClaimAssessment
        {
            ClaimId = id, AssessedById = actorId, Decision = decision,
            SettlementAmount = claim.SettlementAmount.Value, Notes = request.Notes.Trim()
        });
        AddHistory(claim, previous, actorId, $"Claim {decision}. {request.Notes.Trim()}");
        AddOutbox("ClaimDecisionMade", new { claim.Id, claim.ClaimNumber, Decision = decision, claim.SettlementAmount });
        await db.SaveChangesAsync();
        return NoContent();
    }

}
