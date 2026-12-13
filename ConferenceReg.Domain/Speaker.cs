namespace ConferenceReg.Domain
{
    public class Speaker : ConferenceParticipant
    {
        public ICollection<Paper> Papers { get; set; } = new List<Paper>();

        public void UpdatePaper(Paper paper)
        {
            paper.Speaker = this;
            if (!Papers.Contains(paper))
            {
                Papers.Add(paper);
            }
        }

        public Invitation AddCoSpeaker(Paper paper, string fullName, string email)
        {
            var invitation = new Invitation
            {
                RecipientName = fullName,
                RecipientEmail = email,
                InvitedAt = DateTime.UtcNow,
                Paper = paper
            };

            paper.Invitations.Add(invitation);
            return invitation;
        }

        public void AddMaterial(Paper paper, Material material)
        {
            material.Paper = paper;
            paper.Materials.Add(material);
        }
    }
}
