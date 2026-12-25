namespace BasicCrm.Entities;

public class AgentDefinition
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string Prompt { get; set; }
    public int? ProjectId { get; set; }
    public Project? Project { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<AgentRun> Runs { get; set; } = [];
}
