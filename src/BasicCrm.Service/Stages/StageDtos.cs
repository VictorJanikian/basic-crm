using BasicCrm.Entities;

namespace BasicCrm.Service.Stages;

public record StageDto(int Id, string Name, int Order, string Color, bool PromptInteraction, bool IsExit, int ContactCount)
{
    public static StageDto From(PipelineStage stage, int contactCount) =>
        new(stage.Id, stage.Name, stage.Order, stage.Color, stage.PromptInteraction, stage.IsExit, contactCount);
}

public record CreateStageRequest(string Name, string Color, bool PromptInteraction = false, bool IsExit = false);

public record UpdateStageRequest(string Name, string Color, bool PromptInteraction, bool IsExit);

public record ReorderStagesRequest(IReadOnlyList<int> StageIds);
