namespace ConferenceReg.Domain.Applications;

public sealed class Response
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public Guid ModeratorId { get; private set; }
    public ReviewResult Result { get; private set; }
    public string? Comments { get; private set; }

    internal Response(Guid moderatorId, ReviewResult result, string? comments)
    {
        ModeratorId = moderatorId;
        Result = result;
        Comments = comments;
    }
}
