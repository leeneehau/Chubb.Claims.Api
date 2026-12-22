using System.Security.Claims;
using Chubb.Claims.Api.Contracts;
using Chubb.Claims.Api.Data;
using Chubb.Claims.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chubb.Claims.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ClaimsDbContext db, JwtTokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
        if (user is null || !PasswordUtility.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var (token, expiry) = tokens.Create(user);
        return Ok(new LoginResponse(token, expiry, new UserDto(user.Id, user.FullName, user.Email, user.Role, user.Market)));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var user = await db.Users.FindAsync(userId);
        if (user is null) return Unauthorized();
        return Ok(new UserDto(user.Id, user.FullName, user.Email, user.Role, user.Market));
    }
}
