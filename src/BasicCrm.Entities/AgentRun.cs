namespace BasicCrm.Entities;

public class AgentRun
{
    public int Id { get; set; }
    public int AgentDefinitionId { get; set; }
    public AgentDefinition? AgentDefinition { get; set; }
    public AgentRunStatus Status { get; set; }
    public required string Prompt { get; set; }
    public Dictionary<string, string> Inputs { get; set; } = [];
    public string? Transcript { get; set; }
    public string? Error { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
}
