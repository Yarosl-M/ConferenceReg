namespace ConferenceReg.Domain
{
    /// <summary>
    /// Сертификат участия в конференции. На данный момент — просто наличие его в базе данных
    /// используется для проверки.
    /// </summary>
    public class Certificate
    {
        public Guid Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }

        public PaperApplication Application { get; set; } = null!;
        public ConferenceParticipant Participant { get; set; } = null!;
    }
}
