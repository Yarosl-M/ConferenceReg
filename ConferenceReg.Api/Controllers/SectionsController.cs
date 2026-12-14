using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

public sealed record SectionRequest([Required] string Name,
    [property: JsonRequired] DateOnly StartDate, [property: JsonRequired] DateOnly EndDate);

public sealed record SectionDto(Guid Id, string Name, DateOnly StartDate, DateOnly EndDate,
    SectionStatus Status, string? RejectionReason, string? AuthorName)
{
    public static SectionDto From(Section section, string? authorName = null)
        => new(section.Id, section.Name, section.StartDate, section.EndDate,
            section.Status, section.RejectionReason, authorName);
}

[Route("api/sections")]
[Route("api/conferences")]
public sealed class SectionsController(IRepository<Section> sections,
    IRepository<ConferenceParticipant> participants, CurrentAccount current) : ApiController
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IEnumerable<SectionDto>>> List(CancellationToken ct)
    {
        var published = await sections.ListAsync(s => s.Status == SectionStatus.Approved, ct);
        return Ok(published.Select(s => SectionDto.From(s)));
    }

    [HttpGet("proposals"), Authorize(Roles = nameof(Moderator) + "," + nameof(Speaker))]
    public async Task<ActionResult<IEnumerable<SectionDto>>> Proposals(CancellationToken ct)
    {
        if (current.Participant is Speaker author)
        {
            var mine = await sections.ListAsync(s => s.ProposedById == author.Id, ct);
            return Ok(mine.Select(s => SectionDto.From(s)));
        }

        var pending = await sections.ListAsync(s => s.Status == SectionStatus.Pending, ct);
        if (pending.Count == 0) return Ok(Array.Empty<SectionDto>());
        var ids = pending.Select(s => s.ProposedById).OfType<Guid>().Distinct().ToArray();
        var names = (await participants.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id, p => p.Name);
        return Ok(pending.Select(s => SectionDto.From(s, s.ProposedById is Guid id ? names.GetValueOrDefault(id) : null)));
    }

    [HttpGet("{id:guid}"), AllowAnonymous]
    public async Task<ActionResult<SectionDto>> GetById(Guid id, CancellationToken ct)
    {
        var section = await sections.GetByIdAsync(id, ct);
        if (section is null) return NotFound();
        if (section.Status != SectionStatus.Approved && current.Moderator is null &&
            (current.Participant is not Speaker author || section.ProposedById != author.Id))
            return NotFound();
        return SectionDto.From(section);
    }

    [HttpPost, Authorize(Roles = nameof(Moderator) + "," + nameof(Speaker))]
    public async Task<ActionResult<SectionDto>> Create(SectionRequest request, CancellationToken ct)
    {
        var section = current.Moderator is { } moderator
            ? Section.Publish(moderator, request.Name, request.StartDate, request.EndDate)
            : Section.Propose((Speaker)current.Participant!, request.Name, request.StartDate, request.EndDate);
        await sections.AddAsync(section, ct);
        return Created($"/api/sections/{section.Id}", SectionDto.From(section));
    }

    [HttpPost("{id:guid}/approve"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> Approve(Guid id, CancellationToken ct)
        => Decide(id, s => s.Approve(current.Moderator!), ct);

    [HttpPost("{id:guid}/reject"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> Reject(Guid id, RejectionRequest request, CancellationToken ct)
        => Decide(id, s => s.Reject(current.Moderator!, request.Reason), ct);

    private async Task<IActionResult> Decide(Guid id, Action<Section> decide, CancellationToken ct)
    {
        var section = await sections.GetByIdAsync(id, ct);
        if (section is null) return NotFound();
        decide(section);
        await sections.UpdateAsync(section, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}"), Authorize(Roles = nameof(Moderator))]
    public async Task<IActionResult> Update(Guid id, SectionRequest request, CancellationToken ct)
    {
        var section = await sections.GetByIdAsync(id, ct);
        if (section is null) return NotFound();
        section.Update(request.Name, request.StartDate, request.EndDate);
        await sections.UpdateAsync(section, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = nameof(Moderator))]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var section = await sections.GetByIdAsync(id, ct);
        if (section is null) return NotFound();
        await sections.DeleteAsync(section, ct);
        return NoContent();
    }
}
