namespace ConferenceReg.Domain
{
    /// <summary>
    /// Отдельная секция конференции.
    /// </summary>
    public class Section
    {
        public Guid Id { get; set; }
        public int OrdinalNumber { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public string Place { get; set; } = string.Empty;

        public ICollection<PaperApplication> Applications { get; set; } = new List<PaperApplication>();
    }
}
