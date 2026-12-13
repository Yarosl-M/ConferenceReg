namespace ConferenceReg.Domain
{
    public class Application
    {
        public Guid Id { get; set; }
        public ParticipationRole ParticipationRole { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public ApplicationStatus Status { get; set; }

        public ConferenceParticipant Participant { get; set; } = null!;
        public Section Section { get; set; } = null!;
        public Paper? Paper { get; set; }
        public Moderator? Moderator { get; set; }
        public ICollection<Response> Responses { get; set; } = new List<Response>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public Certificate? Certificate { get; set; }

        public void Submit()
        {
            SubmittedAt = DateTime.UtcNow;
            Status = ApplicationStatus.Submitted;
        }

        public void Accept()
        {
            Status = ApplicationStatus.Accepted;
        }

        public void Reject(string reason)
        {
            if (Moderator is null)
            {
                throw new InvalidOperationException("A moderator must be assigned before rejecting an application.");
            }

            Status = ApplicationStatus.Rejected;
            var response = new Response
            {
                Application = this,
                Moderator = Moderator,
                Result = ReviewResult.Rejected,
                Comments = reason,
                CreatedAt = DateTime.UtcNow
            };

            Responses.Add(response);
            Moderator.Responses.Add(response);
        }

        public void Resubmit()
        {
            if (Status != ApplicationStatus.Rejected)
            {
                throw new InvalidOperationException("Only a rejected application can be resubmitted.");
            }

            Submit();
        }
    }
}
