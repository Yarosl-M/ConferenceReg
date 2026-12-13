namespace ConferenceReg.Domain
{
    /// <summary>
    /// Доклад на конференции.
    /// </summary>
    public class Paper
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Annotation { get; set; }
        public ICollection<string> Keywords { get; set; } = new List<string>();
        public string? Text { get; set; }

        public Speaker Speaker { get; set; } = null!;
        public ICollection<PaperApplication> Applications { get; set; } = new List<PaperApplication>();
        public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();
        public ICollection<Material> Materials { get; set; } = new List<Material>();
    }
}
