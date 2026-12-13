using System.Security.Claims;
using ConferenceReg.Contracts;
using ConferenceReg.Domain;
using ConferenceReg.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Api.Controllers;

[ApiController, Route("api/accounts")]
public class AccountsController(ConferenceDb db, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(Registration form)
    {
        ConferenceParticipant? user = form.Role switch
        {
            "Speaker" => new Speaker(),
            "Listener" => new Listener(),
            "CoSpeaker" => new CoSpeaker(),
            _ => null
        };
        if (user is null) return BadRequest("Недопустимая роль.");
        var email = form.Login.Email.Trim().ToLowerInvariant();
        if (email == "moderator@conference.local") return Conflict("Этот адрес зарезервирован.");
        user.UpdateProfile(form.Name.Trim(), email);
        user.WorkplaceOrStudyPlace = form.Workplace.Trim();
        user.PhoneNumber = form.Phone.Trim();
        if (!string.IsNullOrWhiteSpace(form.Degree)) user.Degrees.Add(form.Degree.Trim());
        if (!string.IsNullOrWhiteSpace(form.Title)) user.Titles.Add(form.Title.Trim());
        user.CreatedAt = DateTime.UtcNow;
        user.PasswordHash = hasher.HashPassword(user, form.Login.Password);
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Conflict("Адрес уже зарегистрирован.");
        }
        return Ok();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(Credentials form)
    {
        var email = form.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user == null || hasher.VerifyHashedPassword(user, user.PasswordHash, form.Password)
                == PasswordVerificationResult.Failed)
            return Unauthorized("Проверьте почту и пароль.");

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.GetType().Name)
        }, BearerTokenDefaults.AuthenticationScheme);
        return SignIn(new ClaimsPrincipal(identity), BearerTokenDefaults.AuthenticationScheme);
    }

    [Authorize, HttpGet("me")]
    public Profile Me() => new(User.Identity!.Name!, User.FindFirstValue(ClaimTypes.Email)!,
        User.FindFirstValue(ClaimTypes.Role)!);
}
