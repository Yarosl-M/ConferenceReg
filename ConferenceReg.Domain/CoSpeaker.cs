namespace ConferenceReg.Domain
{
    public class CoSpeaker : ConferenceParticipant
    {
        public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

        public void ConfirmParticipation(Invitation invitation)
        {
            invitation.CoSpeaker = this;
            invitation.Confirm();
            Invitations.Add(invitation);
        }
    }
}
