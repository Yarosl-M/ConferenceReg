using System.Security.Claims;
using ConferenceReg.Contracts;
using ConferenceReg.Domain;
using ConferenceReg.Infrastructure.Data;
using ConferenceReg.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Api.Controllers;

[ApiController, Authorize, Route("api/applications")]
public class ApplicationsController(ConferenceDb db, ApplicationRepository repository) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<User> CurrentAsync() => db.Users.SingleAsync(u => u.Id == UserId);

    private ApplicationInfo Describe(PaperApplication a)
    {
        bool owner = a.Participant.Id == UserId;
        bool guest = User.IsInRole(nameof(CoSpeaker));
        return new(a.Id, a.Participant.Name, a.ParticipationRole.ToString(), a.Status.ToString(),
            a.Section.Id, a.Section.Name, a.Paper?.Name, a.Paper?.Annotation,
            owner && a.Paper != null ? a.Paper.Invitations.Select(i =>
                new InvitationInfo(i.RecipientName, i.RecipientEmail, i.Id, i.Status == InvitationStatus.Confirmed)).ToArray() : [],
            guest ? [] : a.Responses.OrderByDescending(r => r.CreatedAt)
                .Select(r => new Decision(r.Result.ToString(), r.Comments, r.CreatedAt)).ToArray(),
            guest ? null : a.Certificate?.Number, a.Moderator?.Id == UserId);
    }

    [HttpGet]
    public async Task<ApplicationInfo[]> List() =>
        (await repository.ListAsync(await CurrentAsync())).Select(Describe).ToArray();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApplicationInfo>> Get(Guid id)
    {
        var a = await repository.GetAsync(id);
        if (a == null) return NotFound();
        if (a.Participant.Id == UserId ||
            (User.IsInRole(nameof(Moderator)) && a.Status != ApplicationStatus.Draft) ||
            (a.Status == ApplicationStatus.Accepted && a.Paper?.Invitations.Any(i =>
                i.CoSpeaker?.Id == UserId && i.Status == InvitationStatus.Confirmed) == true))
            return Describe(a);
        return NotFound();
    }

    [HttpPost, Authorize(Roles = "Listener,Speaker")]
    public async Task<IActionResult> Create(Draft draft)
    {
        var participant = (ConferenceParticipant)await CurrentAsync();
        var a = new PaperApplication
        {
            Participant = participant,
            ParticipationRole = participant is Speaker ? ParticipationRole.Speaker : ParticipationRole.Listener
        };
        if (await ApplyDraft(a, draft) is { } error) return BadRequest(error);
        await repository.AddAsync(a);
        return CreatedAtAction(nameof(Get), new { id = a.Id }, Describe(a));
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Listener,Speaker")]
    public async Task<IActionResult> Update(Guid id, Draft draft)
    {
        var a = await repository.GetAsync(id);
        if (a == null || a.Participant.Id != UserId) return NotFound();
        if (a.Status is not (ApplicationStatus.Draft or ApplicationStatus.Rejected))
            return Conflict("Изменить можно только черновик или отклонённую заявку.");
        if (await ApplyDraft(a, draft) is { } error) return BadRequest(error);
        await repository.UpdateAsync(a);
        return Ok(Describe(a));
    }

    private async Task<string?> ApplyDraft(PaperApplication a, Draft draft)
    {
        var section = await db.Sections.FindAsync(draft.SectionId);
        if (section == null) return "Выберите секцию.";
        a.Section = section;
        if (a.Participant is not Speaker speaker)
            return draft.Guests.Length == 0 && string.IsNullOrWhiteSpace(draft.Title) &&
                string.IsNullOrWhiteSpace(draft.Annotation) ? null : "Слушатель регистрируется без доклада.";
        if (string.IsNullOrWhiteSpace(draft.Title)) return "Укажите название доклада.";
        var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { speaker.Email };
        if (draft.Guests.Any(g => g == null || !addresses.Add(g.Email.Trim())))
            return "Проверьте адреса содокладчиков. Нельзя приглашать себя или повторять адрес.";
        var paper = a.Paper ??= new Paper { Speaker = speaker };
        paper.Name = draft.Title.Trim();
        paper.Annotation = draft.Annotation?.Trim();
        foreach (var old in paper.Invitations.Where(i => !addresses.Contains(i.RecipientEmail)).ToArray())
            paper.Invitations.Remove(old);
        foreach (var guest in draft.Guests)
        {
            var email = guest.Email.Trim().ToLowerInvariant();
            var invitation = paper.Invitations.SingleOrDefault(i => i.RecipientEmail == email);
            if (invitation == null) speaker.AddCoSpeaker(paper, guest.Name.Trim(), email);
            else invitation.RecipientName = guest.Name.Trim();
        }
        return null;
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Listener,Speaker")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var a = await repository.GetAsync(id);
        if (a == null || a.Participant.Id != UserId) return NotFound();
        if (a.Status != ApplicationStatus.Draft) return Conflict("Удалить можно только черновик.");
        await repository.DeleteAsync(a);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit"), Authorize(Roles = "Listener,Speaker")]
    public async Task<IActionResult> Submit(Guid id)
    {
        var a = await repository.GetAsync(id);
        if (a == null || a.Participant.Id != UserId) return NotFound();
        if (a.Status == ApplicationStatus.Draft) a.Submit();
        else if (a.Status == ApplicationStatus.Rejected) a.Resubmit();
        else return Conflict("Заявка уже отправлена.");
        await repository.UpdateAsync(a);
        return Ok(Describe(a));
    }

    [HttpPost("{id:guid}/review"), Authorize(Roles = "Moderator")]
    public async Task<IActionResult> ReviewApplication(Guid id)
    {
        var a = await repository.GetAsync(id);
        if (a == null) return NotFound();
        if (a.Status != ApplicationStatus.Submitted) return Conflict("Заявка недоступна для проверки.");
        ((Moderator)await CurrentAsync()).ReviewApplication(a);
        await repository.UpdateAsync(a);
        return Ok(Describe(a));
    }

    [HttpPost("{id:guid}/decision"), Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Decide(Guid id, [FromQuery] bool? accept, Review review)
    {
        var a = await repository.GetAsync(id);
        if (a == null) return NotFound();
        if (a.Status != ApplicationStatus.UnderReview || a.Moderator?.Id != UserId)
            return Conflict("Сначала возьмите заявку на проверку.");
        if (accept == true)
        {
            a.Moderator.AcceptApplication(a);
            a.Certificate = new Certificate
            {
                Number = $"CR-{a.Id:N}", IssuedAt = DateTime.UtcNow, Participant = a.Participant, Application = a
            };
        }
        else if (accept == false && !string.IsNullOrWhiteSpace(review.Comment))
            a.Moderator.RejectApplication(a, review.Comment.Trim());
        else return BadRequest("Укажите решение и причину отказа при отклонении.");
        await repository.UpdateAsync(a);
        return Ok(Describe(a));
    }

    [HttpPost("invitations/{code:guid}/confirm"), Authorize(Roles = "CoSpeaker")]
    public async Task<IActionResult> Confirm(Guid code)
    {
        var guest = (CoSpeaker)await CurrentAsync();
        var invitation = await db.Invitations.SingleOrDefaultAsync(i =>
            i.Id == code && i.RecipientEmail == guest.Email &&
            i.Paper.Applications.Any(a => a.Status != ApplicationStatus.Draft));
        if (invitation == null) return NotFound("Проверьте код, почту и отправку заявки.");
        if (invitation.Status == InvitationStatus.Confirmed) return Conflict("Вы уже приняли приглашение.");
        guest.ConfirmParticipation(invitation);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
