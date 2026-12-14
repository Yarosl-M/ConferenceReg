using ConferenceReg.Domain.Papers;
using ConferenceReg.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConferenceReg.Infrastructure.Persistence.Configurations;

internal sealed class PaperConfiguration : IEntityTypeConfiguration<Paper>
{
    public void Configure(EntityTypeBuilder<Paper> builder)
    {
        builder.HasOne<Speaker>().WithMany().HasForeignKey(p => p.SpeakerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(p => p.Keywords);
        builder.PrimitiveCollection<List<string>>("_keywords").HasColumnName("Keywords");

        builder.OwnsMany(p => p.Invitations, invitations =>
        {
            invitations.ToTable("Invitations");
            invitations.WithOwner().HasForeignKey("PaperId");
            invitations.HasKey(i => i.Id);
            invitations.Property(i => i.Id).ValueGeneratedNever();
            invitations.HasIndex("PaperId", nameof(Invitation.CoSpeakerId)).IsUnique();
            invitations.HasOne<Speaker>().WithMany().HasForeignKey(i => i.CoSpeakerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.OwnsMany(p => p.Materials, materials =>
        {
            materials.ToTable("Materials");
            materials.WithOwner().HasForeignKey("PaperId");
            materials.HasKey(m => m.Id);
            materials.Property(m => m.Id).ValueGeneratedNever();
            materials.Property(m => m.FileUri).HasConversion<string>();
        });
    }
}
