using ConferenceReg.Domain.Sections;
using ConferenceReg.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Api;

public static class DevelopmentDataSeeder
{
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
        var seedIds = SeedSections.Select(section => section.Id).ToArray();
        var existingIds = await db.Sections.Where(section => seedIds.Contains(section.Id))
            .Select(section => section.Id).ToHashSetAsync(ct);

        foreach (var section in SeedSections.Where(section => !existingIds.Contains(section.Id)))
        {
            var entity = Section.CreatePublished(section.Name, section.StartDate, section.EndDate);
            db.Entry(entity).Property(s => s.Id).CurrentValue = section.Id;
            db.Sections.Add(entity);
        }

        await db.SaveChangesAsync(ct);
    }
}
