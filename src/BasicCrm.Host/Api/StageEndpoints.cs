using BasicCrm.Service.Stages;

namespace BasicCrm.Host.Api;

public static class StageEndpoints
{
    public static RouteGroupBuilder MapStageEndpoints(this RouteGroupBuilder api)
    {
        var stages = api.MapGroup("/projects/{projectId:int}/stages").WithTags("Stages");

        stages.MapGet("/", (int projectId, StageService service, CancellationToken ct) =>
            service.ListAsync(projectId, ct));

        stages.MapPost("/", async (int projectId, CreateStageRequest request, StageService service, CancellationToken ct) =>
        {
            var stage = await service.CreateAsync(projectId, request, ct);
            return Results.Created($"/api/projects/{projectId}/stages/{stage.Id}", stage);
        });

        stages.MapPut("/{stageId:int}", (int projectId, int stageId, UpdateStageRequest request, StageService service, CancellationToken ct) =>
            service.UpdateAsync(projectId, stageId, request, ct));

        stages.MapDelete("/{stageId:int}", async (int projectId, int stageId, StageService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(projectId, stageId, ct);
            return Results.NoContent();
        });

        stages.MapPut("/order", (int projectId, ReorderStagesRequest request, StageService service, CancellationToken ct) =>
            service.ReorderAsync(projectId, request, ct));

        return api;
    }
}
