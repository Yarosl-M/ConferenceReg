namespace ConferenceReg.Domain.Applications;

public sealed class Certificate
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Number { get; private set; }
    public Uri? FileUri { get; private set; }
    public DateTime IssuedAt { get; private set; } = DateTime.UtcNow;

    internal Certificate(string number, Uri? fileUri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        Number = number;
        FileUri = fileUri;
    }
}
