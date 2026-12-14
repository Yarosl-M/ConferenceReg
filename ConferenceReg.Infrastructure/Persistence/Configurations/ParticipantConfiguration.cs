using ConferenceReg.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConferenceReg.Infrastructure.Persistence.Configurations;

internal sealed class ParticipantConfiguration : IEntityTypeConfiguration<ConferenceParticipant>
{
    public void Configure(EntityTypeBuilder<ConferenceParticipant> builder)
    {
        builder.HasDiscriminator<string>("Role")
            .HasValue<Speaker>(nameof(Speaker))
            .HasValue<Listener>(nameof(Listener));

        builder.Ignore(p => p.Achievements);
        builder.PrimitiveCollection<List<string>>("_achievements").HasColumnName("Achievements");
    }
}
