using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Abstractions;

public interface ICrmDbContext
{
    DbSet<Project> Projects { get; }
    DbSet<PipelineStage> PipelineStages { get; }
    DbSet<CustomFieldDefinition> CustomFieldDefinitions { get; }
    DbSet<Contact> Contacts { get; }
    DbSet<StageTransition> StageTransitions { get; }
    DbSet<Interaction> Interactions { get; }
    DbSet<Message> Messages { get; }
    DbSet<ParserProfile> ParserProfiles { get; }
    DbSet<Setting> Settings { get; }
    DbSet<AgentDefinition> AgentDefinitions { get; }
    DbSet<AgentRun> AgentRuns { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
