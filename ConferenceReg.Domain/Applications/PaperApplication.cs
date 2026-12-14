using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;

namespace ConferenceReg.Domain.Applications;

public sealed class PaperApplication : IAggregateRoot
{
    private readonly List<Notification> _notifications = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ParticipantId { get; private set; }
    public Guid SectionId { get; private set; }
    public Guid? PaperId { get; private set; }
    public Guid? ModeratorId { get; private set; }
    public ParticipationRole ParticipationRole { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Draft;
    public Response? Response { get; private set; }
    public IReadOnlyCollection<Notification> Notifications => _notifications.AsReadOnly();
    public Certificate? Certificate { get; private set; }

    private PaperApplication() { }

    public PaperApplication(ConferenceParticipant participant, Section section, Paper? paper = null)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ParticipantId = participant.Id;
        UpdateDraft(participant, section, paper);
    }

    public void UpdateDraft(ConferenceParticipant participant, Section section, Paper? paper)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(section);
        if (Status != ApplicationStatus.Draft || ParticipantId != participant.Id)
            throw new DomainConflictException("Участник может изменить только свой черновик.");
        if (section.Status != SectionStatus.Approved)
            throw new DomainConflictException("Для участия выберите опубликованную секцию.");

        ParticipationRole = participant switch
        {
            Listener when paper is null => ParticipationRole.Listener,
            Speaker when paper?.SpeakerId == participant.Id => ParticipationRole.Speaker,
            Speaker when paper?.HasInvitation(participant.Id) == true => ParticipationRole.CoSpeaker,
            _ => throw new ArgumentException("Доклад не соответствует роли участника.", nameof(paper))
        };
        SectionId = section.Id;
        PaperId = paper?.Id;
    }

    public void Submit()
    {
        if (Status != ApplicationStatus.Draft)
            throw new DomainConflictException("Подать можно только черновик.");

        SubmittedAt = DateTime.UtcNow;
        ChangeStatus(ApplicationStatus.Submitted, "Заявка подана.");
    }

    public void Resubmit()
    {
        if (Status != ApplicationStatus.Rejected)
            throw new DomainConflictException("Повторно подать можно только отклонённую заявку.");

        SubmittedAt = DateTime.UtcNow;
        ModeratorId = null;
        ChangeStatus(ApplicationStatus.Submitted, "Заявка подана повторно.");
    }

    internal void StartReview(Moderator moderator)
    {
        ArgumentNullException.ThrowIfNull(moderator);
        if (Status != ApplicationStatus.Submitted)
            throw new DomainConflictException("Заявка не ожидает рассмотрения.");

        ModeratorId = moderator.Id;
        ChangeStatus(ApplicationStatus.UnderReview, "Заявка на рассмотрении.");
    }

    internal void Accept(Moderator moderator) => Decide(moderator, ReviewResult.Accepted, null);

    internal void Reject(Moderator moderator, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Decide(moderator, ReviewResult.Rejected, reason);
    }

    private void Decide(Moderator moderator, ReviewResult result, string? comments)
    {
        ArgumentNullException.ThrowIfNull(moderator);
        if (Status != ApplicationStatus.UnderReview || ModeratorId != moderator.Id)
            throw new DomainConflictException("Решение принимает модератор, рассматривающий заявку.");

        Response = new Response(moderator.Id, result, comments);
        if (result == ReviewResult.Accepted)
            ChangeStatus(ApplicationStatus.Accepted, "Заявка принята.");
        else
            ChangeStatus(ApplicationStatus.Rejected, $"Заявка отклонена. {comments}");
    }

    private void ChangeStatus(ApplicationStatus status, string message)
    {
        Status = status;
        _notifications.Add(new Notification(message, status));
    }

    public Certificate IssueCertificate(string number, Uri? fileUri)
    {
        if (Status != ApplicationStatus.Accepted || Certificate is not null)
            throw new DomainConflictException("Сертификат выдаётся однократно по принятой заявке.");

        Certificate = new Certificate(number, fileUri);
        return Certificate;
    }
}
