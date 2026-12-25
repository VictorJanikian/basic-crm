using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Infrastructure.Persistence;

public class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options), ICrmDbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<PipelineStage> PipelineStages => Set<PipelineStage>();
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<StageTransition> StageTransitions => Set<StageTransition>();
    public DbSet<Interaction> Interactions => Set<Interaction>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ParserProfile> ParserProfiles => Set<ParserProfile>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<AgentDefinition> AgentDefinitions => Set<AgentDefinition>();
    public DbSet<AgentRun> AgentRuns => Set<AgentRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }
}
