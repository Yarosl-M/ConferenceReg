using ConferenceReg.Domain.Repositories;
using ConferenceReg.Infrastructure.Persistence;
using ConferenceReg.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceReg.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ConferenceRegDbContext>(options =>
            options.UseSqlite(connectionString, sqlite =>
                sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IFileStore, SqliteFileStore>();
        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ConferenceRegDbContext>();
        await db.Database.EnsureCreatedAsync();
        await UpgradeSectionsAsync(db);
        // Старые аккаунты сохраняют ID и приглашения. Роль в заявках остаётся прежней.
        await db.Database.ExecuteSqlRawAsync("UPDATE Participants SET Role = 'Speaker' WHERE Role = 'CoSpeaker'");
    }

    // EnsureCreated не добавляет столбцы в уже существующую таблицу SQLite.
    private static async Task UpgradeSectionsAsync(ConferenceRegDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var columns = await db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Sections')").ToListAsync();
        if (!columns.Contains("Status"))
        {
            // Секции из предыдущей версии уже входили в программу.
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Sections ADD COLUMN Status TEXT NOT NULL DEFAULT 'Approved'");
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Sections ADD COLUMN ProposedById TEXT REFERENCES Participants(Id) ON DELETE SET NULL");
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Sections ADD COLUMN ReviewedById TEXT REFERENCES Moderators(Id) ON DELETE SET NULL");
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Sections ADD COLUMN RejectionReason TEXT");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IX_Sections_ProposedById ON Sections(ProposedById)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IX_Sections_ReviewedById ON Sections(ReviewedById)");
        }
        await transaction.CommitAsync();
    }
}
