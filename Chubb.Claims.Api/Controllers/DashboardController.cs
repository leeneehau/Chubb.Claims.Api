using Chubb.Claims.Api.Contracts;
using Chubb.Claims.Api.Data;
using Chubb.Claims.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chubb.Claims.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = Roles.Staff)]
public sealed class DashboardController(ClaimsDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary()
    {
        var claims = db.Claims.AsNoTracking();
        var total = await claims.CountAsync();
        var submitted = await claims.CountAsync(x => x.Status == ClaimStatus.Submitted);
        var assigned = await claims.CountAsync(x => x.Status == ClaimStatus.Assigned);
        var assessing = await claims.CountAsync(x => x.Status == ClaimStatus.UnderAssessment);
        var awaiting = await claims.CountAsync(x => x.Status == ClaimStatus.AwaitingInformation);
        var approved = await claims.CountAsync(x => x.Status == ClaimStatus.Approved);
        var rejected = await claims.CountAsync(x => x.Status == ClaimStatus.Rejected);
        var exposure = await claims.Where(x => x.Status != ClaimStatus.Approved && x.Status != ClaimStatus.Rejected)
            .Select(x => (decimal?)x.EstimatedLoss).SumAsync() ?? 0m;
        var settlement = await claims.Where(x => x.Status == ClaimStatus.Approved)
            .Select(x => x.SettlementAmount).SumAsync() ?? 0m;

        var workloadByOfficer = await db.Claims
            .AsNoTracking()
            .Where(x => x.AssignedToId.HasValue
                && x.Status != ClaimStatus.Approved
                && x.Status != ClaimStatus.Rejected)
            .GroupBy(x => x.AssignedToId!.Value)
            .Select(g => new
            {
                OfficerId = g.Key,
                ActiveClaims = g.Count()
            })
            .OrderByDescending(x => x.ActiveClaims)
            .ToListAsync();

        var officerIds = workloadByOfficer
            .Select(x => x.OfficerId)
            .ToList();

        var officers = await db.Users
            .AsNoTracking()
            .Where(x => officerIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                x.FullName
            })
            .ToDictionaryAsync(x => x.Id, x => x.FullName);

        var active = workloadByOfficer
            .Where(x => officers.ContainsKey(x.OfficerId))
            .Select(x => new OfficerWorkloadDto(
                x.OfficerId,
                officers[x.OfficerId],
                x.ActiveClaims
            ))
            .ToList();

        return Ok(new DashboardSummaryDto(total, submitted, assigned, assessing, awaiting, approved, rejected, exposure, settlement, active));
    }
}
