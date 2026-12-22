using Chubb.Claims.Api.Contracts;
using Chubb.Claims.Api.Data;
using Chubb.Claims.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chubb.Claims.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Staff)]
public sealed class UsersController(ClaimsDbContext db) : ControllerBase
{
    [HttpGet("claims-officers")]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> ClaimsOfficers()
    {
        var users = await db.Users.AsNoTracking().Where(x => x.Role == Roles.ClaimsOfficer)
            .OrderBy(x => x.FullName)
            .Select(x => new UserDto(x.Id, x.FullName, x.Email, x.Role, x.Market))
            .ToListAsync();
        return Ok(users);
    }
}
