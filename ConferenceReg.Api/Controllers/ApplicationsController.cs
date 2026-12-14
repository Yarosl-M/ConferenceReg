using ConferenceReg.Api.Contracts;
using ConferenceReg.Api.Security;
using ConferenceReg.Domain;
using ConferenceReg.Domain.Applications;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers;

public sealed class ApplicationsController(
    IRepository<PaperApplication> applications,
    IRepository<Section> sections,
    IRepository<Paper> papers,
    IFileStore files,
    CurrentAccount current) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaperApplication>>> List(CancellationToken ct)
    {
        if (current.Participant is { } participant)
            return Ok(await applications.ListAsync(a => a.ParticipantId == participant.Id, ct));

        return Ok(await applications.ListAsync(a => a.Status != ApplicationStatus.Draft, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaperApplication>> GetById(Guid id, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application is null) return NotFound();
        if (current.Participant?.Id != application.ParticipantId &&
            (current.Moderator is null || application.Status == ApplicationStatus.Draft))
            return Forbid();
        return application;
    }

    [HttpPost]
    public async Task<ActionResult<PaperApplication>> Create(DraftRequest request, CancellationToken ct)
    {
        if (current.Participant is not { } participant) return Forbid();
        var section = await sections.GetByIdAsync(request.GetSectionId(), ct);
        if (section is null) return NotFound();
        var paper = request.PaperId is Guid paperId ? await papers.GetByIdAsync(paperId, ct) : null;
        if (request.PaperId.HasValue && paper is null) return NotFound();

        var application = new PaperApplication(participant, section, paper);
        await applications.AddAsync(application, ct);
        return CreatedAtAction(nameof(GetById), new { application.Id }, application);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, DraftRequest request, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application is null) return NotFound();
        if (current.Participant is not { } participant || participant.Id != application.ParticipantId)
            return Forbid();

        var section = await sections.GetByIdAsync(request.GetSectionId(), ct);
        if (section is null) return NotFound();
        var paper = request.PaperId is Guid paperId ? await papers.GetByIdAsync(paperId, ct) : null;
        if (request.PaperId.HasValue && paper is null) return NotFound();

        application.UpdateDraft(participant, section, paper);
        await applications.UpdateAsync(application, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application is null) return NotFound();
        if (current.Participant?.Id != application.ParticipantId) return Forbid();
        if (application.Status != ApplicationStatus.Draft)
            return Conflict("Удалить можно только черновик.");

        await applications.DeleteAsync(application, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application is null) return NotFound();
        if (current.Participant?.Id != application.ParticipantId) return Forbid();
        application.Submit();
        await applications.UpdateAsync(application, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/review"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> Review(Guid id, CancellationToken ct)
        => Moderate(id, (moderator, application) => moderator.ReviewApplication(application), ct);

    [HttpPost("{id:guid}/accept"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> Accept(Guid id, CancellationToken ct)
        => Moderate(id, (moderator, application) => moderator.AcceptApplication(application), ct);

    [HttpPost("{id:guid}/reject"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> Reject(Guid id, RejectionRequest request, CancellationToken ct)
        => Moderate(id, (moderator, application) => moderator.RejectApplication(application, request.Reason), ct);

    [HttpPost("{id:guid}/certificate"), Authorize(Roles = nameof(Moderator))]
    public Task<IActionResult> IssueCertificate(Guid id, CertificateRequest request, CancellationToken ct)
        => Moderate(id, (_, application) => application.IssueCertificate(request.Number, Upload.WebAddress(request.FileUri)), ct);

    [HttpPost("{id:guid}/certificate/file"), Authorize(Roles = nameof(Moderator))]
    [RequestSizeLimit(Upload.RequestLimit)]
    public async Task<IActionResult> IssueFile(Guid id, [FromForm] string number, IFormFile file, CancellationToken ct)
    {
        var data = await Upload.ReadAsync(file, ct);
        return await Moderate(id, (_, application) =>
        {
            var certificate = application.IssueCertificate(number, null);
            files.Add(certificate.Id, data, applicationId: id);
        }, ct);
    }

    [HttpGet("{id:guid}/certificate/file")]
    public async Task<IActionResult> DownloadCertificate(Guid id, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application == null) return NotFound();
        if (current.Moderator == null && current.Participant?.Id != application.ParticipantId) return Forbid();
        if (application.Certificate is not { FileUri: null } certificate) return NotFound();
        var data = await files.ReadAsync(certificate.Id, ct);
        return data == null ? NotFound() : File(data.Content, "application/octet-stream", data.Name);
    }

    private async Task<IActionResult> Moderate(Guid id, Action<Moderator, PaperApplication> action, CancellationToken ct)
    {
        var application = await applications.GetByIdAsync(id, ct);
        if (application is null) return NotFound();
        action(current.Moderator!, application);
        await applications.UpdateAsync(application, ct);
        return NoContent();
    }
}
