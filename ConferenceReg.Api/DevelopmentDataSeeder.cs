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

        foreach (var section in SeedSections)
        {
            var id = section.Id.ToString();
            var status = SectionStatus.Approved.ToString();
            var startDate = section.StartDate.ToString("yyyy-MM-dd");
            var endDate = section.EndDate.ToString("yyyy-MM-dd");
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Sections (Id, Name, StartDate, EndDate, Status, ProposedById, ReviewedById, RejectionReason)
                SELECT {id}, {section.Name}, {startDate}, {endDate}, {status}, NULL, NULL, NULL
                WHERE NOT EXISTS (SELECT 1 FROM Sections WHERE Id = {id})
                """, ct);
        }
    }
}
