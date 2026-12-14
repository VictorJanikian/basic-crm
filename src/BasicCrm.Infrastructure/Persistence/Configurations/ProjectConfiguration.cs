using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.Property(project => project.Name).HasMaxLength(120);
        builder.Property(project => project.Color).HasMaxLength(20);

        builder.HasMany(project => project.Stages)
            .WithOne(stage => stage.Project)
            .HasForeignKey(stage => stage.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(project => project.CustomFields)
            .WithOne(field => field.Project)
            .HasForeignKey(field => field.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(project => project.Contacts)
            .WithOne(contact => contact.Project)
            .HasForeignKey(contact => contact.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
