using ConferenceReg.Domain.Participants;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Api;

public static class DevelopmentDataSeeder
{
    private const string SeedPassword = "password";

    private static readonly (Guid Id, string Name, string Email) SeedModerator =
        (new("1f21a201-7cc2-4c0e-bb4f-a25f6313b401"), "Модератор конференции", "moderator@example.org");

    private static readonly (Guid Id, string Name, DateOnly StartDate, DateOnly EndDate)[] SeedSections =
    [
        (new("d3a29b18-9a65-4f4b-9c44-001000000001"), "Информационные системы и технологии", new(2027, 4, 15), new(2027, 4, 16)),
        (new("d3a29b18-9a65-4f4b-9c44-001000000002"), "Искусственный интеллект и анализ данных", new(2027, 4, 17), new(2027, 4, 18)),
        (new("d3a29b18-9a65-4f4b-9c44-001000000003"), "Робототехника и интеллектуальные технологии в автоматизации", new(2027, 4, 19), new(2027, 4, 20))
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ConferenceRegDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<string>>();
        var moderator = await db.Moderators.SingleOrDefaultAsync(m => m.Id == SeedModerator.Id, ct);
        if (moderator is null)
        {
            moderator = new Moderator(SeedModerator.Name, SeedModerator.Email,
                hasher.HashPassword(SeedModerator.Email, SeedPassword))
            {
                Id = SeedModerator.Id
            };
            db.Moderators.Add(moderator);
        }

        var seedIds = SeedSections.Select(section => section.Id).ToArray();
        var existingIds = await db.Sections.Where(section => seedIds.Contains(section.Id))
            .Select(section => section.Id).ToHashSetAsync(ct);

        for (var index = 0; index < SeedSections.Length; index++)
        {
            var section = SeedSections[index];
            if (existingIds.Contains(section.Id)) continue;

            var entity = Section.Publish(moderator, section.Name, section.StartDate, section.EndDate);
            db.Entry(entity).Property(s => s.Id).CurrentValue = section.Id;
            db.Sections.Add(entity);
        }

        await db.SaveChangesAsync(ct);
    }
}
