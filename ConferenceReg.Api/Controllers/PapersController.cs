using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

public sealed class PapersController(
    IRepository<Paper> papers,
    IRepository<ConferenceParticipant> participants,
    IFileStore files,
    CurrentAccount current) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PaperDto>>> List(CancellationToken ct)
    {
        var visible = current.Participant switch
        {
            Speaker speaker => await papers.ListAsync(p => p.SpeakerId == speaker.Id ||
                p.Invitations.Any(i => i.CoSpeakerId == speaker.Id), ct),
            _ => await papers.ListAsync(ct)
        };
        return Ok(visible.Select(p => PaperDto.From(p, current.Participant?.Id)));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaperDto>> GetById(Guid id, CancellationToken ct)
    {
        var paper = await papers.GetByIdAsync(id, ct);
        if (paper is null) return NotFound();
        if (current.Participant is { } participant && !participant.CanViewPaper(paper)) return Forbid();
        var ids = paper.Invitations.Select(i => i.CoSpeakerId).ToArray();
        Dictionary<Guid, string>? names = null;
        if (ids.Length > 0 && (current.Moderator != null || current.Participant?.Id == paper.SpeakerId))
            names = (await participants.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id, p => p.Name);
        return PaperDto.From(paper, current.Participant?.Id, names);
    }

    [HttpPost, Authorize(Roles = nameof(Speaker))]
    public async Task<ActionResult<PaperDto>> Create(CreatePaperRequest request, CancellationToken ct)
    {
        var speaker = (Speaker)current.Participant!;
        var paper = speaker.CreatePaper(request.Name, request.Annotation, request.Keywords ?? [], request.Text);
        var names = new Dictionary<Guid, string>();
        foreach (var value in request.CoSpeakers ?? [])
        {
            var guest = await FindSpeaker(value, ct);
            speaker.AddCoSpeaker(paper, guest);
            names.Add(guest.Id, guest.Name);
        }
        await papers.AddAsync(paper, ct);
        return CreatedAtAction(nameof(GetById), new { paper.Id }, PaperDto.From(paper, speaker.Id, names));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, PaperRequest request, CancellationToken ct)
        => await Edit(id, (author, paper) =>
            author.UpdatePaper(paper, request.Name, request.Annotation, request.Keywords ?? [], request.Text), ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var paper = await papers.GetByIdAsync(id, ct);
        if (paper is null) return NotFound();
        if (current.Participant?.Id != paper.SpeakerId) return Forbid();
        await papers.DeleteAsync(paper, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/materials")]
    public async Task<IActionResult> AddMaterial(Guid id, MaterialRequest request, CancellationToken ct)
        => await Edit(id, (author, paper) => author.AddMaterial(paper, request.FileName, Upload.WebAddress(request.FileUri)), ct);

    [HttpPut("{id:guid}/materials/{materialId:guid}")]
    public async Task<IActionResult> UpdateMaterial(Guid id, Guid materialId, MaterialRequest request, CancellationToken ct)
        => await SaveMaterial(id, materialId, request, null, ct);

    [HttpPost("{id:guid}/materials/file"), Authorize(Roles = nameof(Speaker))]
    [RequestSizeLimit(Upload.RequestLimit)]
    public Task<IActionResult> AddFile(Guid id, IFormFile file, CancellationToken ct)
        => SaveMaterial(id, null, null, file, ct);

    [HttpPut("{id:guid}/materials/{materialId:guid}/file"), Authorize(Roles = nameof(Speaker))]
    [RequestSizeLimit(Upload.RequestLimit)]
    public Task<IActionResult> ReplaceFile(Guid id, Guid materialId, IFormFile file, CancellationToken ct)
        => SaveMaterial(id, materialId, null, file, ct);

    private async Task<IActionResult> SaveMaterial(Guid id, Guid? materialId, MaterialRequest? link,
        IFormFile? file, CancellationToken ct)
    {
        if (current.Participant is not Speaker author) return Forbid();
        var paper = await papers.GetByIdAsync(id, ct);
        if (paper == null) return NotFound();
        if (paper.SpeakerId != author.Id) return Forbid();
        var data = file == null ? null : await Upload.ReadAsync(file, ct);
        if (materialId is Guid key)
        {
            author.UpdateMaterial(paper, key, data?.Name ?? link!.FileName,
                link == null ? null : Upload.WebAddress(link.FileUri));
            await files.ReplaceAsync(key, id, data, ct);
        }
        else
        {
            var material = author.AddMaterial(paper, data!.Name, null);
            files.Add(material.Id, data, paperId: id);
        }
        await papers.UpdateAsync(paper, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/materials/{materialId:guid}/file")]
    public async Task<IActionResult> DownloadFile(Guid id, Guid materialId, CancellationToken ct)
    {
        var paper = await papers.GetByIdAsync(id, ct);
        if (paper == null) return NotFound();
        if (current.Participant is { } participant && !participant.CanViewPaper(paper)) return Forbid();
        if (!paper.Materials.Any(m => m.Id == materialId && m.FileUri == null)) return NotFound();
        var data = await files.ReadAsync(materialId, ct);
        return data == null ? NotFound() : File(data.Content, "application/octet-stream", data.Name);
    }

    [HttpPost("{id:guid}/invitations"), Authorize(Roles = nameof(Speaker))]
    public async Task<IActionResult> Invite(Guid id, InvitationRequest request, CancellationToken ct)
    {
        if (request.CoSpeakerId.HasValue && !string.IsNullOrWhiteSpace(request.Speaker))
            return BadRequest("Укажите одного докладчика.");
        var guest = await FindSpeaker(request.CoSpeakerId?.ToString() ?? request.Speaker, ct);
        return await Edit(id, (author, paper) => author.AddCoSpeaker(paper, guest), ct);
    }

    private async Task<Speaker> FindSpeaker(string? input, CancellationToken ct)
    {
        var value = input?.Trim();
        if (string.IsNullOrEmpty(value)) throw new ArgumentException("Введите ФИО, почту или ID докладчика.");
        if (Guid.TryParse(value, out var id))
        {
            if (await participants.GetByIdAsync(id, ct) is Speaker speaker) return speaker;
        }
        else
        {
            var email = value.ToLowerInvariant();
            var matches = await participants.ListAsync(p => p is Speaker &&
                (p.Name == value || p.Email.ToLower() == email), ct);
            if (matches.Count == 1) return (Speaker)matches[0];
            if (matches.Count > 1)
                throw new ArgumentException("Найдено несколько докладчиков. Укажите уникальную почту или ID.");
        }
        throw new ArgumentException("Докладчик не найден. Проверьте ФИО, почту или ID и регистрацию в качестве докладчика.");
    }

    [HttpPost("{id:guid}/invitations/{invitationId:guid}/confirm"), Authorize(Roles = nameof(Speaker))]
    public async Task<IActionResult> Confirm(Guid id, Guid invitationId, CancellationToken ct)
    {
        var paper = await papers.GetByIdAsync(id, ct);
        var invitation = paper?.Invitations.SingleOrDefault(i => i.Id == invitationId);
        if (paper is null || invitation is null) return NotFound();
        if (current.Participant is not Speaker guest || guest.Id != invitation.CoSpeakerId) return Forbid();
        guest.ConfirmParticipation(invitation);
        await papers.UpdateAsync(paper, ct);
        return NoContent();
    }

    private async Task<IActionResult> Edit(Guid id, Action<Speaker, Paper> edit, CancellationToken ct)
    {
        if (current.Participant is not Speaker author) return Forbid();
        var paper = await papers.GetByIdAsync(id, ct);
        if (paper is null) return NotFound();
        if (paper.SpeakerId != author.Id) return Forbid();
        edit(author, paper);
        await papers.UpdateAsync(paper, ct);
        return NoContent();
    }
}
