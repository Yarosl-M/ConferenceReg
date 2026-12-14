using ConferenceReg.Domain.Applications;
using ConferenceReg.Domain.Sections;
using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConferenceReg.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<PaperApplication>
{
    public void Configure(EntityTypeBuilder<PaperApplication> builder)
    {
        builder.Property(a => a.ParticipationRole).HasConversion<string>();
        builder.Property(a => a.Status).HasConversion<string>().IsConcurrencyToken();

        builder.HasOne<ConferenceParticipant>().WithMany().HasForeignKey(a => a.ParticipantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Section>().WithMany().HasForeignKey(a => a.SectionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Paper>().WithMany().HasForeignKey(a => a.PaperId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Moderator>().WithMany().HasForeignKey(a => a.ModeratorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(a => a.Response, response =>
        {
            response.ToTable("Responses");
            response.WithOwner().HasForeignKey("ApplicationId");
            response.HasKey(r => r.Id);
            response.Property(r => r.Id).ValueGeneratedNever();
            response.Property(r => r.Result).HasConversion<string>();
            response.HasOne<Moderator>().WithMany().HasForeignKey(r => r.ModeratorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.OwnsOne(a => a.Certificate, certificate =>
        {
            certificate.ToTable("Certificates");
            certificate.WithOwner().HasForeignKey("ApplicationId");
            certificate.HasKey(c => c.Id);
            certificate.Property(c => c.Id).ValueGeneratedNever();
            certificate.Property(c => c.FileUri).HasConversion<string>();
        });

        builder.OwnsMany(a => a.Notifications, notifications =>
        {
            notifications.ToTable("Notifications");
            notifications.WithOwner().HasForeignKey("ApplicationId");
            notifications.HasKey(n => n.Id);
            notifications.Property(n => n.Id).ValueGeneratedNever();
            notifications.Property(n => n.ApplicationStatus).HasConversion<string>();
        });
    }
}
