namespace ConferenceReg.Domain.Repositories;

public sealed record FileData(string Name, byte[] Content);

// Запись файла и изменение агрегата фиксируются одним вызовом SaveChangesAsync.
public interface IFileStore
{
    void Add(Guid id, FileData file, Guid? paperId = null, Guid? applicationId = null);
    Task ReplaceAsync(Guid id, Guid paperId, FileData? file, CancellationToken ct);
    Task<FileData?> ReadAsync(Guid id, CancellationToken ct);
}
