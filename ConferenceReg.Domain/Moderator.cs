namespace ConferenceReg.Domain
{
    public class Moderator : User
    {
        public ICollection<Application> Applications { get; set; } = new List<Application>();
        public ICollection<Response> Responses { get; set; } = new List<Response>();

        public void ReviewApplication(Application application)
        {
            application.Moderator = this;
            application.Status = ApplicationStatus.UnderReview;
            Applications.Add(application);
        }

        public void AcceptApplication(Application application)
        {
            application.Moderator = this;
            application.Accept();
            AddResponse(application, ReviewResult.Accepted, null);
        }

        public void RejectApplication(Application application, string reason)
        {
            application.Moderator = this;
            application.Reject(reason);
        }

        private void AddResponse(Application application, ReviewResult result, string? comments)
        {
            var response = new Response
            {
                Application = application,
                Moderator = this,
                Result = result,
                Comments = comments,
                CreatedAt = DateTime.UtcNow
            };

            application.Responses.Add(response);
            Responses.Add(response);
        }
    }
}
