namespace ConferenceReg.Domain
{
    // для чего это уведомление вообще???
    public class Notification
    {
        public Guid Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public ApplicationStatus ApplicationStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SentAt { get; set; }

        public ConferenceParticipant Participant { get; set; } = null!;
        public PaperApplication Application { get; set; } = null!;
    }
}
