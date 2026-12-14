using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class CustomFieldDefinitionConfiguration : IEntityTypeConfiguration<CustomFieldDefinition>
{
    public void Configure(EntityTypeBuilder<CustomFieldDefinition> builder)
    {
        builder.Property(field => field.Key).HasMaxLength(60);
        builder.Property(field => field.Label).HasMaxLength(120);
        builder.Property(field => field.Type).HasMaxLength(20);
        builder.HasIndex(field => new { field.ProjectId, field.Key }).IsUnique();
    }
}
