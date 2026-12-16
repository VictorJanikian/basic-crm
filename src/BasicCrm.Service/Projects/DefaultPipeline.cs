using BasicCrm.Entities;

namespace BasicCrm.Service.Projects;

public static class DefaultPipeline
{
    public static List<PipelineStage> Create() =>
    [
        new() { Name = "Prospectar", Order = 1, Color = "#94a3b8" },
        new() { Name = "Prospectado", Order = 2, Color = "#3b82f6", PromptInteraction = true },
        new() { Name = "Follow-up", Order = 3, Color = "#f59e0b", PromptInteraction = true },
        new() { Name = "Fechado", Order = 4, Color = "#10b981", PromptInteraction = true },
        new() { Name = "Perdido", Order = 5, Color = "#f43f5e", PromptInteraction = true, IsExit = true },
    ];
}
