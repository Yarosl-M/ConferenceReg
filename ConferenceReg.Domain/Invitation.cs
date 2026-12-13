namespace ConferenceReg.Domain
{
    /// <summary>
    /// Приглашение содокладчику
    /// </summary>
    public class Invitation
    {
        public Guid Id { get; set; }
        public string RecipientName { get; set; } = string.Empty;
        public string RecipientEmail { get; set; } = string.Empty;
        public DateTime InvitedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public InvitationStatus Status { get; set; }

        public Paper Paper { get; set; } = null!;
        public CoSpeaker? CoSpeaker { get; set; }

        public void Confirm()
        {
            Status = InvitationStatus.Confirmed;
            ConfirmedAt = DateTime.UtcNow;
        }
    }
}
