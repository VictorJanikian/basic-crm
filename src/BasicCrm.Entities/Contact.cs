using System.Text.Json;

namespace BasicCrm.Entities;

public class Contact
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int StageId { get; set; }
    public required string Name { get; set; }
    public string? Company { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Instagram { get; set; }
    public string? Source { get; set; }
    public string? Notes { get; set; }
    public Dictionary<string, JsonElement> CustomFields { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime StageChangedAt { get; set; }

    public Project? Project { get; set; }
    public PipelineStage? Stage { get; set; }
    public List<Interaction> Interactions { get; set; } = [];
    public List<StageTransition> StageTransitions { get; set; } = [];
}
