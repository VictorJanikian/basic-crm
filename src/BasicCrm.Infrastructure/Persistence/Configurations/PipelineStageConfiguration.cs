using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class PipelineStageConfiguration : IEntityTypeConfiguration<PipelineStage>
{
    public void Configure(EntityTypeBuilder<PipelineStage> builder)
    {
        builder.Property(stage => stage.Name).HasMaxLength(80);
        builder.Property(stage => stage.Color).HasMaxLength(20);
        builder.HasIndex(stage => new { stage.ProjectId, stage.Order });
    }
}
