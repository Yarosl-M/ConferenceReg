namespace ConferenceReg.Domain
{
    /// <summary>
    /// Заявка на доклад
    /// </summary>
    public class PaperApplication
    {
        // теперь (apparently) сама проверяет, допустимы ли разнзые действия с ней
        // при принятии или отклонении также создаёт ответ модератора (условно говоря,
        // теперь в самой заявке прописаны бизнес-правила)

        private readonly List<Response> _responses = new();

        public Guid Id { get; set; }
        public ParticipationRole ParticipationRole { get; set; }
        public DateTime? SubmittedAt { get; private set; }
        public ApplicationStatus Status { get; private set; }

        public ConferenceParticipant Participant { get; set; } = null!;
        public Section Section { get; set; } = null!;
        public Paper? Paper { get; set; }
        public Moderator? Moderator { get; private set; }
        public IReadOnlyCollection<Response> Responses => _responses;
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public Certificate? Certificate { get; set; }

        public void Submit()
        {
            if (Status != ApplicationStatus.Draft)
            {
                throw new InvalidOperationException("Only a draft application can be submitted.");
            }

            SubmittedAt = DateTime.UtcNow;
            Status = ApplicationStatus.Submitted;
        }

        public void Review(Moderator moderator)
        {
            ArgumentNullException.ThrowIfNull(moderator);
            if (Status != ApplicationStatus.Submitted)
            {
                throw new InvalidOperationException("Only a submitted application can be reviewed.");
            }

            Moderator = moderator;
            Status = ApplicationStatus.UnderReview;
            if (!moderator.Applications.Contains(this))
            {
                moderator.Applications.Add(this);
            }
        }

        public void Accept(Moderator moderator)
        {
            CompleteReview(moderator, ReviewResult.Accepted, null, ApplicationStatus.Accepted);
        }

        public void Reject(Moderator moderator, string reason)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);
            CompleteReview(moderator, ReviewResult.Rejected, reason, ApplicationStatus.Rejected);
        }

        public void Resubmit()
        {
            if (Status != ApplicationStatus.Rejected)
            {
                throw new InvalidOperationException("Only a rejected application can be resubmitted.");
            }

            SubmittedAt = DateTime.UtcNow;
            Status = ApplicationStatus.Submitted;
            Moderator = null;
        }

        private void CompleteReview(Moderator moderator, ReviewResult result, string? comments, ApplicationStatus status)
        {
            ArgumentNullException.ThrowIfNull(moderator);
            if (Status != ApplicationStatus.UnderReview || Moderator != moderator)
            {
                throw new InvalidOperationException("The application must be under review by this moderator.");
            }

            Status = status;
            var response = new Response
            {
                Application = this,
                Moderator = moderator,
                Result = result,
                Comments = comments,
                CreatedAt = DateTime.UtcNow
            };

            _responses.Add(response);
            moderator.Responses.Add(response);
        }
    }
}
