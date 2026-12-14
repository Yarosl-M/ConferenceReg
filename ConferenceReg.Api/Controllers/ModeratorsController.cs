using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

[Authorize(Roles = nameof(Moderator))]
public sealed class ModeratorsController(
    IRepository<Moderator> moderators,
    IPasswordHasher<string> hasher,
    IConfiguration configuration,
    CurrentAccount current) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ModeratorDto>>> List(CancellationToken ct)
        => Ok((await moderators.ListAsync(ct)).Select(ModeratorDto.From));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ModeratorDto>> GetById(Guid id, CancellationToken ct)
    {
        var moderator = await moderators.GetByIdAsync(id, ct);
        return moderator is null ? NotFound() : ModeratorDto.From(moderator);
    }

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<ModeratorDto>> Create(CreateModeratorRequest request,
        [FromHeader(Name = "X-Moderator-Key")] string? key, CancellationToken ct)
    {
        var configuredKey = configuration["ModeratorSetupKey"];
        if (current.Moderator is null && (string.IsNullOrWhiteSpace(configuredKey) || key != configuredKey))
            return Forbid();

        var moderator = new Moderator(request.Name, request.Email, hasher.HashPassword(request.Email, request.Password));
        await moderators.AddAsync(moderator, ct);
        return CreatedAtAction(nameof(GetById), new { moderator.Id }, ModeratorDto.From(moderator));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, ProfileRequest request, CancellationToken ct)
    {
        if (current.Moderator is not { } moderator || moderator.Id != id) return Forbid();
        moderator.UpdateProfile(request.Name, request.Email);
        await moderators.UpdateAsync(moderator, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (current.Moderator is not { } moderator || moderator.Id != id) return Forbid();
        await moderators.DeleteAsync(moderator, ct);
        return NoContent();
    }
}
