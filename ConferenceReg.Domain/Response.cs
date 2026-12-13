namespace ConferenceReg.Domain
{
    /// <summary>
    /// Ответ модератора на заявку на доклад
    /// </summary>
    public class Response
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public ReviewResult Result { get; set; }
        public string? Comments { get; set; }

        public PaperApplication Application { get; set; } = null!;
        public Moderator Moderator { get; set; } = null!;
    }
}
