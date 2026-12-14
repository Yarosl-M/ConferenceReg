namespace ConferenceReg.Infrastructure.Repositories;

public sealed class DataConflictException(string message, Exception cause) : Exception(message, cause);
