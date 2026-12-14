using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

public sealed class ParticipantsController(
    IRepository<ConferenceParticipant> participants,
    IPasswordHasher<string> hasher,
    CurrentAccount current) : ApiController
{
    [HttpGet, Authorize(Roles = nameof(Moderator))]
    public async Task<ActionResult<IEnumerable<ParticipantDto>>> List(CancellationToken ct)
        => Ok((await participants.ListAsync(ct)).Select(ParticipantDto.From));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ParticipantDto>> GetById(Guid id, CancellationToken ct)
    {
        if (current.Moderator is null && current.Participant?.Id != id) return Forbid();
        var participant = await participants.GetByIdAsync(id, ct);
        return participant is null ? NotFound() : ParticipantDto.From(participant);
    }

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<ParticipantDto>> Create(CreateParticipantRequest request, CancellationToken ct)
    {
        var hash = hasher.HashPassword(request.Email, request.Password);
        ConferenceParticipant participant = request.Role switch
        {
            ParticipantRole.Speaker => new Speaker(request.Name, request.Email, hash),
            ParticipantRole.Listener => new Listener(request.Name, request.Email, hash),
            _ => throw new ArgumentException("Неизвестная роль участника.")
        };
        request.ApplyTo(participant);
        await participants.AddAsync(participant, ct);
        return CreatedAtAction(nameof(GetById), new { participant.Id }, ParticipantDto.From(participant));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, ParticipantProfileRequest request, CancellationToken ct)
    {
        if (current.Participant is not { } participant || participant.Id != id) return Forbid();
        request.ApplyTo(participant);
        await participants.UpdateAsync(participant, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (current.Participant is not { } participant || participant.Id != id) return Forbid();
        await participants.DeleteAsync(participant, ct);
        return NoContent();
    }
}
