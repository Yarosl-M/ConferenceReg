using ConferenceReg.Domain.Repositories;
using ConferenceReg.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Infrastructure.Repositories;

internal sealed class StoredFile
{
    public Guid Id { get; init; }
    public Guid? PaperId { get; init; }
    public Guid? ApplicationId { get; init; }
    public required string Name { get; set; }
    public required byte[] Content { get; set; }
}

internal sealed class SqliteFileStore(ConferenceRegDbContext db) : IFileStore
{
    private readonly DbSet<StoredFile> files = db.Set<StoredFile>();

    public void Add(Guid id, FileData file, Guid? paperId = null, Guid? applicationId = null)
        => files.Add(new StoredFile
        {
            Id = id, PaperId = paperId, ApplicationId = applicationId,
            Name = file.Name, Content = file.Content
        });

    public async Task ReplaceAsync(Guid id, Guid paperId, FileData? file, CancellationToken ct)
    {
        var existing = await files.SingleOrDefaultAsync(f => f.Id == id && f.PaperId == paperId, ct);
        if (existing == null)
        {
            if (file != null) Add(id, file, paperId: paperId);
        }
        else if (file == null) files.Remove(existing);
        else
        {
            existing.Name = file.Name;
            existing.Content = file.Content;
        }
    }

    public Task<FileData?> ReadAsync(Guid id, CancellationToken ct)
        => files.Where(f => f.Id == id).Select(f => new FileData(f.Name, f.Content)).SingleOrDefaultAsync(ct);
}
