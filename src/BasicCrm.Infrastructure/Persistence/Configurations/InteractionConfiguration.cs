using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class InteractionConfiguration : IEntityTypeConfiguration<Interaction>
{
    public void Configure(EntityTypeBuilder<Interaction> builder)
    {
        builder.Property(interaction => interaction.OccurredAt).HasConversion(LocalWallClockConverter.Instance);
        builder.Property(interaction => interaction.Channel).HasMaxLength(20);

        builder.HasMany(interaction => interaction.Messages)
            .WithOne(message => message.Interaction)
            .HasForeignKey(message => message.InteractionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(interaction => new { interaction.ContactId, interaction.OccurredAt });
    }
}
