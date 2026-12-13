using ConferenceReg.Domain;
using ConferenceReg.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Infrastructure.Repository;

public class ApplicationRepository(ConferenceDb db)
{
    private IQueryable<PaperApplication> Details => db.Applications.AsSplitQuery()
        .Include(a => a.Participant).Include(a => a.Section)
        .Include(a => a.Paper).ThenInclude(p => p!.Invitations).ThenInclude(i => i.CoSpeaker)
        .Include(a => a.Moderator).Include(a => a.Responses).Include(a => a.Certificate);

    public Task<List<PaperApplication>> ListAsync(User user)
    {
        var query = user switch
        {
            Moderator => Details.Where(a => a.Status != ApplicationStatus.Draft),
            CoSpeaker => Details.Where(a => a.Status == ApplicationStatus.Accepted && a.Paper != null &&
                a.Paper.Invitations.Any(i => i.CoSpeaker == user && i.Status == InvitationStatus.Confirmed)),
            _ => Details.Where(a => a.Participant == user)
        };
        return query.OrderByDescending(a => a.SubmittedAt).ThenBy(a => a.Id).ToListAsync();
    }

    public Task<PaperApplication?> GetAsync(Guid id) => Details.SingleOrDefaultAsync(a => a.Id == id);

    public async Task AddAsync(PaperApplication application)
    {
        db.Applications.Add(application);
        await db.SaveChangesAsync();
    }

    public Task UpdateAsync(PaperApplication application)
    {
        // Changes to the tracked graph include review decisions and invitations.
        if (db.Entry(application).State == EntityState.Detached)
            throw new InvalidOperationException("Load the application before editing it.");
        return db.SaveChangesAsync();
    }

    public async Task DeleteAsync(PaperApplication application)
    {
        db.Applications.Remove(application);
        if (application.Paper is { } paper && !await db.Applications.AnyAsync(a => a.Id != application.Id && a.Paper == paper))
            db.Papers.Remove(paper);
        await db.SaveChangesAsync();
    }
}
