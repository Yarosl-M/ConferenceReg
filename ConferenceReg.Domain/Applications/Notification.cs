namespace ConferenceReg.Domain.Applications;

public sealed class Notification
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Message { get; private set; }
    public ApplicationStatus ApplicationStatus { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; private set; }

    internal Notification(string message, ApplicationStatus applicationStatus)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        Message = message;
        ApplicationStatus = applicationStatus;
    }

    public void MarkSent() => SentAt ??= DateTime.UtcNow;
}
