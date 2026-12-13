namespace ConferenceReg.Domain
{
    /// <summary>
    /// Проверяет отправленные заявки на доклады
    /// </summary>
    public class Moderator : User
        // теперь (apparently too) методы просто передают действие заявке (т. е. вызывают методы
        // Application), а не делают что-то с ней сами
    {
        public ICollection<Application> Applications { get; set; } = new List<Application>();
        public ICollection<Response> Responses { get; set; } = new List<Response>();

        public void ReviewApplication(Application application)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Review(this);
        }

        public void AcceptApplication(Application application)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Accept(this);
        }

        public void RejectApplication(Application application, string reason)
        {
            ArgumentNullException.ThrowIfNull(application);
            application.Reject(this, reason);
        }
    }
}
