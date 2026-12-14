using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

public sealed record LoginRequest([Required] string Password, Guid? AccountId = null, string? Login = null);

public sealed class SessionController(
    IRepository<ConferenceParticipant> participants,
    IRepository<Moderator> moderators,
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IPasswordHasher<string> hasher) : ApiController
{
    [HttpGet]
    public IActionResult Profile([FromServices] CurrentAccount current)
    {
        if (current.Participant is { } participant) return Ok(ParticipantDto.From(participant));
        return Ok(ModeratorDto.From(current.Moderator!));
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        Guid accountId;
        Moderator? loginModerator = null;
        if (!string.IsNullOrWhiteSpace(request.Login))
        {
            if (request.AccountId.HasValue) return BadRequest("Укажите только логин или ID.");
            var login = request.Login.Trim();
            if (string.Equals(login, LocalModerator.Login, StringComparison.OrdinalIgnoreCase))
                accountId = LocalModerator.Id;
            else if (environment.IsDevelopment())
            {
                loginModerator = (await moderators.ListAsync(
                    moderator => moderator.Email.ToLower() == login.ToLower(), ct)).SingleOrDefault();
                if (loginModerator is null) return Unauthorized();
                accountId = loginModerator.Id;
            }
            else return Unauthorized();
        }
        else if (request.AccountId is Guid id) accountId = id;
        else return BadRequest("Укажите логин или ID учётной записи.");

        ConferenceParticipant? participant = null;
        if (accountId == LocalModerator.Id)
        {
            var hash = configuration["LocalModeratorPasswordHash"];
            if (!environment.IsDevelopment() || string.IsNullOrWhiteSpace(hash) ||
                hasher.VerifyHashedPassword(LocalModerator.Login, hash, request.Password) == PasswordVerificationResult.Failed)
                return Unauthorized();

            if (await moderators.GetByIdAsync(accountId, ct) == null)
            {
                var account = new Moderator("Модератор", "moderator@localhost.test", hash) { Id = accountId };
                await moderators.AddAsync(account, ct);
            }
        }
        else
        {
            participant = await participants.GetByIdAsync(accountId, ct);
            Moderator? moderator = null;
            if (participant is null)
                moderator = loginModerator ?? await moderators.GetByIdAsync(accountId, ct);
            var hash = participant?.PasswordHash ?? moderator?.PasswordHash;
            if (hash is null || hasher.VerifyHashedPassword(participant?.Email ?? moderator!.Email,
                    hash, request.Password) == PasswordVerificationResult.Failed)
                return Unauthorized();
        }

        var identity = new ClaimsIdentity(BearerTokenDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, accountId.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Role, participant?.GetType().Name ?? nameof(Moderator)));
        return SignIn(new ClaimsPrincipal(identity), BearerTokenDefaults.AuthenticationScheme);
    }
}
