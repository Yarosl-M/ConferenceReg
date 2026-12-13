namespace ConferenceReg.Domain
{
    /// <summary>
    /// Материалы доклада (файлы)
    /// </summary>
    public class Material
    {
        public Guid Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public Uri FileUri { get; set; } = null!;

        public Paper Paper { get; set; } = null!;
    }
}
