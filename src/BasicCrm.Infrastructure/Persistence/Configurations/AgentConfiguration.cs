using System.Text.Json;
using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class AgentDefinitionConfiguration : IEntityTypeConfiguration<AgentDefinition>
{
    public void Configure(EntityTypeBuilder<AgentDefinition> builder)
    {
        builder.Property(agent => agent.Name).HasMaxLength(100);
        builder.Property(agent => agent.Description).HasMaxLength(300);

        builder.HasOne(agent => agent.Project)
            .WithMany()
            .HasForeignKey(agent => agent.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(agent => agent.Runs)
            .WithOne(run => run.AgentDefinition)
            .HasForeignKey(run => run.AgentDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AgentRunConfiguration : IEntityTypeConfiguration<AgentRun>
{
    public void Configure(EntityTypeBuilder<AgentRun> builder)
    {
        builder.Property(run => run.Status).HasMaxLength(20);
        builder.Property(run => run.Inputs)
            .HasConversion(
                inputs => JsonSerializer.Serialize(inputs, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonSerializerOptions.Default) ?? new(),
                new ValueComparer<Dictionary<string, string>>(
                    (left, right) => left!.Count == right!.Count && !left.Except(right).Any(),
                    inputs => inputs.Aggregate(0, (hash, pair) => HashCode.Combine(hash, pair.Key, pair.Value)),
                    inputs => new Dictionary<string, string>(inputs)))
            .HasColumnType("TEXT");

        builder.HasIndex(run => run.StartedAt);
    }
}
