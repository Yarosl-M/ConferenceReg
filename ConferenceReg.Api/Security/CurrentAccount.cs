using System.Security.Claims;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ConferenceReg.Api.Security;

// Загружаем действующую учётную запись в той же области, что и репозитории контроллера.
public sealed class CurrentAccount(
    IWebHostEnvironment environment,
    IRepository<ConferenceParticipant> participants,
    IRepository<Moderator> moderators) : IAsyncActionFilter
{
    public ConferenceParticipant? Participant { get; private set; }
    public Moderator? Moderator { get; private set; }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated == true)
        {
            var id = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == LocalModerator.Id && !environment.IsDevelopment())
            {
                context.Result = new UnauthorizedResult();
                return;
            }
            var ct = context.HttpContext.RequestAborted;
            if (user.IsInRole(nameof(Moderator)))
                Moderator = await moderators.GetByIdAsync(id, ct);
            else
                Participant = await participants.GetByIdAsync(id, ct);

            if (Moderator is null && Participant is null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }
        }

        await next();
    }
}
