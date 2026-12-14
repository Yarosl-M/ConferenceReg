using ConferenceReg.Domain.Applications;

namespace ConferenceReg.Domain.Participants;

public sealed class Moderator : IAggregateRoot
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; }

    public Moderator(string name, string email, string passwordHash)
    {
        UpdateProfile(name, email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }

    public void UpdateProfile(string name, string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Name = name;
        Email = email;
    }

    public void ReviewApplication(PaperApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.StartReview(this);
    }

    public void AcceptApplication(PaperApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.Accept(this);
    }

    public void RejectApplication(PaperApplication application, string reason)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.Reject(this, reason);
    }
}
