namespace ConferenceReg.Domain
{
    /// <summary>
    /// Отдельная секция конференции.
    /// </summary>
    public class Workshop
    {
        public Guid Id { get; set; }
        public int OrdinalNumber { get; set; } // для упорядочивания в списках (?????)
        public string Name { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public string Place {  get; set; }
    }
}
