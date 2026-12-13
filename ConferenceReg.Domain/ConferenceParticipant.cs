namespace ConferenceReg.Domain
{
    public abstract class ConferenceParticipant : User
    {
        public string? PhoneNumber { get; set; }
        public string? WorkplaceOrStudyPlace { get; set; }
        /// <summary>
        /// Учёная степень/степени (кандидат наук, доктор наук и т. п.)
        /// </summary>
        public ICollection<string> Degrees { get; set; } = new List<string>();
        /// <summary>
        /// Учёное звание/звания (профессор, доцент)
        /// </summary>
        public ICollection<string> Titles { get; set; } = new List<string>();
        /// <summary>
        /// Академические и пр. достижения
        /// </summary>
        public ICollection<string> Achievements { get; set; } = new List<string>();
        public string? SpinCode { get; set; }

        public ICollection<Application> Applications { get; set; } = new List<Application>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();

        public void SubmitApplication(Application application)
        {
            application.Participant = this;
            Applications.Add(application);
        }
    }
}
