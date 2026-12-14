using ConferenceReg.Domain.Applications;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Papers;

namespace ConferenceReg.Domain.Participants;

public abstract class ConferenceParticipant : IAggregateRoot
{
    private List<string> _achievements = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? WorkplaceOrStudyPlace { get; private set; }
    public string? Degree { get; private set; }
    public string? Title { get; private set; }
    public string? SpinCode { get; private set; }
    public IReadOnlyList<string> Achievements => _achievements.AsReadOnly();

    protected ConferenceParticipant(string name, string email, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
    }

    public void UpdateProfile(string name, string email, string? phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Name = name;
        Email = email;
        PhoneNumber = phoneNumber;
    }

    public void UpdateQualifications(string? workplaceOrStudyPlace, string? degree,
        string? title, string? spinCode, IEnumerable<string> achievements)
    {
        _achievements = achievements.ToList();
        WorkplaceOrStudyPlace = workplaceOrStudyPlace;
        Degree = degree;
        Title = title;
        SpinCode = spinCode;
    }

    public PaperApplication SubmitApplication(Section section, Paper? paper = null)
    {
        var application = new PaperApplication(this, section, paper);
        application.Submit();
        return application;
    }

    public Response? ViewResponse(PaperApplication application)
    {
        if (application.ParticipantId != Id)
            throw new DomainConflictException("Можно просматривать ответ только на свою заявку.");

        return application.Response;
    }

    public bool CanViewPaper(Paper paper)
        => this is Listener || paper.SpeakerId == Id || paper.HasInvitation(Id);

    public Paper ViewPaper(Paper paper)
    {
        if (!CanViewPaper(paper))
            throw new DomainConflictException("Нет доступа к докладу.");

        return paper;
    }
}
