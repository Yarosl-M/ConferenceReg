namespace ConferenceReg.Domain.Papers;

public sealed class Material
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string FileName { get; private set; } = null!;
    public Uri? FileUri { get; private set; }

    internal Material(string fileName, Uri? fileUri)
    {
        Update(fileName, fileUri);
    }

    internal void Update(string fileName, Uri? fileUri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        FileName = fileName;
        FileUri = fileUri;
    }
}
