namespace ConferenceReg.Domain.Participants;

public sealed class Listener(string name, string email, string passwordHash)
    : ConferenceParticipant(name, email, passwordHash);
