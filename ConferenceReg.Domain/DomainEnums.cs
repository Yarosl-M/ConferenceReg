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
}
