using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class StageTransitionConfiguration : IEntityTypeConfiguration<StageTransition>
{
    public void Configure(EntityTypeBuilder<StageTransition> builder)
    {
        builder.Property(transition => transition.FromStageName).HasMaxLength(80);
        builder.Property(transition => transition.ToStageName).HasMaxLength(80);

        builder.HasOne(transition => transition.FromStage)
            .WithMany()
            .HasForeignKey(transition => transition.FromStageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(transition => transition.ToStage)
            .WithMany()
            .HasForeignKey(transition => transition.ToStageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(transition => transition.Interaction)
            .WithMany()
            .HasForeignKey(transition => transition.InteractionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(transition => new { transition.ContactId, transition.At });
    }
}
