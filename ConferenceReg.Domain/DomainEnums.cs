namespace ConferenceReg.Domain
{
    public enum ParticipationRole
    {
        Speaker,
        CoSpeaker,
        Listener
    }

    public enum ApplicationStatus
    {
        Draft,
        Submitted,
        UnderReview,
        Accepted,
        Rejected
    }

    public enum ReviewResult
    {
        Accepted,
        Rejected
    }

    /// <summary>
    /// Статус приглашения содокладчику
    /// </summary>
    public enum InvitationStatus
    {
        PendingConfirmation,
        Confirmed
    }
}
