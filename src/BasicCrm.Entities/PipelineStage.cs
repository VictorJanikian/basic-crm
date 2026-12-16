namespace BasicCrm.Entities;

public class PipelineStage
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public required string Name { get; set; }
    public int Order { get; set; }
    public required string Color { get; set; }
    public bool PromptInteraction { get; set; }
    public bool IsExit { get; set; }

    public Project? Project { get; set; }
}
