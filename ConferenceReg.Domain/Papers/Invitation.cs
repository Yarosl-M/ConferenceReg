namespace ConferenceReg.Domain.Papers;

public sealed class Invitation
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CoSpeakerId { get; private set; }
    public DateTime InvitedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; private set; }

    internal Invitation(Guid coSpeakerId)
    {
        CoSpeakerId = coSpeakerId;
    }

    internal void Confirm() => ConfirmedAt ??= DateTime.UtcNow;
}
