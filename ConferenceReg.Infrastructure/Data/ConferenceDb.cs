using ConferenceReg.Domain;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Infrastructure.Data;

public class ConferenceDb(DbContextOptions<ConferenceDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<PaperApplication> Applications => Set<PaperApplication>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Paper> Papers => Set<Paper>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().HasIndex(u => u.Email).IsUnique();
        model.Entity<Listener>();
        model.Entity<Speaker>();
        model.Entity<CoSpeaker>();
        model.Entity<Moderator>();

        var application = model.Entity<PaperApplication>();
        application.Property(a => a.Status).IsConcurrencyToken();
        application.HasOne(a => a.Participant).WithMany(p => p.Applications).OnDelete(DeleteBehavior.Restrict);
        application.HasOne(a => a.Section).WithMany(s => s.Applications).OnDelete(DeleteBehavior.Restrict);
        application.HasOne(a => a.Paper).WithMany(p => p.Applications).OnDelete(DeleteBehavior.Restrict);
        application.HasOne(a => a.Certificate).WithOne(c => c.Application)
            .HasForeignKey<Certificate>("ApplicationId");
        model.Entity<Certificate>().HasIndex(c => c.Number).IsUnique();
        model.Entity<Certificate>().HasOne(c => c.Participant).WithMany(p => p.Certificates)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Notification>().HasOne(n => n.Participant).WithMany(p => p.Notifications)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Invitation>().Property(i => i.Status).IsConcurrencyToken();
        model.Entity<Invitation>().HasIndex("PaperId", nameof(Invitation.RecipientEmail)).IsUnique();
        model.Entity<Material>().Property(m => m.FileUri).HasConversion<string>();

        model.Entity<Section>().HasData(
            new Section { Id = Guid.Parse("27602bae-4161-4fd8-9d6d-77a72992a301"), OrdinalNumber = 1,
                Name = "Информационные системы", Place = "Аудитория 301",
                StartDateTime = new(2027, 4, 15, 10, 0, 0), EndDateTime = new(2027, 4, 15, 12, 0, 0) },
            new Section { Id = Guid.Parse("27602bae-4161-4fd8-9d6d-77a72992a302"), OrdinalNumber = 2,
                Name = "Сети и телекоммуникации", Place = "Аудитория 302",
                StartDateTime = new(2027, 4, 15, 12, 30, 0), EndDateTime = new(2027, 4, 15, 14, 30, 0) },
            new Section { Id = Guid.Parse("27602bae-4161-4fd8-9d6d-77a72992a303"), OrdinalNumber = 3,
                Name = "Искусственный интеллект", Place = "Аудитория 303",
                StartDateTime = new(2027, 4, 15, 15, 0, 0), EndDateTime = new(2027, 4, 15, 17, 0, 0) });
    }
}
