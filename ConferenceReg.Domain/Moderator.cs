namespace ConferenceReg.Domain
{
    /// <summary>
    /// Проверяет отправленные заявки на доклады
    /// </summary>
    public class Moderator : User
        // теперь (apparently too) методы просто передают действие заявке (т. е. вызывают методы
        // PaperApplication), а не делают что-то с ней сами
    {
        public ICollection<PaperApplication> Applications { get; set; } = new List<PaperApplication>();
        public ICollection<Response> Responses { get; set; } = new List<Response>();

        public void ReviewApplication(PaperApplication application)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Review(this);
        }

        public void AcceptApplication(PaperApplication application)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Accept(this);
        }

        public void RejectApplication(PaperApplication application, string reason)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Reject(this, reason);
        }
    }
}
