namespace ConferenceReg.Domain;

public sealed class DomainConflictException(string message) : InvalidOperationException(message);
