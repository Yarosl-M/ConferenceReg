using ConferenceReg.Domain.Applications;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;
using ConferenceReg.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ConferenceReg.Infrastructure.Persistence;

public sealed class ConferenceRegDbContext(DbContextOptions<ConferenceRegDbContext> options)
    : DbContext(options)
{
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ConferenceParticipant> Participants => Set<ConferenceParticipant>();
    public DbSet<Moderator> Moderators => Set<Moderator>();
    public DbSet<Paper> Papers => Set<Paper>();
    public DbSet<PaperApplication> Applications => Set<PaperApplication>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Section>(section =>
        {
            section.Property(s => s.Status).HasConversion<string>().IsConcurrencyToken();
            section.HasOne<Speaker>().WithMany().HasForeignKey(s => s.ProposedById).OnDelete(DeleteBehavior.SetNull);
            section.HasOne<Moderator>().WithMany().HasForeignKey(s => s.ReviewedById).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<StoredFile>(files =>
        {
            files.ToTable("StoredFiles", table => table.HasCheckConstraint("CK_StoredFiles_Owner",
                "(PaperId IS NULL) <> (ApplicationId IS NULL)"));
            files.Property(f => f.Id).ValueGeneratedNever();
            files.HasOne<Paper>().WithMany().HasForeignKey(f => f.PaperId).OnDelete(DeleteBehavior.Cascade);
            files.HasOne<PaperApplication>().WithMany().HasForeignKey(f => f.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConferenceRegDbContext).Assembly);
    }

    // SQLite не хранит DateTime.Kind. Все даты событий в Domain создаются в UTC.
    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
