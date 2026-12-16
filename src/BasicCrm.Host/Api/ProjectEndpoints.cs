using BasicCrm.Service.Projects;

namespace BasicCrm.Host.Api;

public static class ProjectEndpoints
{
    public static RouteGroupBuilder MapProjectEndpoints(this RouteGroupBuilder api)
    {
        var projects = api.MapGroup("/projects").WithTags("Projects");

        projects.MapGet("/", (ProjectService service, bool includeArchived = false, CancellationToken ct = default) =>
            service.ListAsync(includeArchived, ct));

        projects.MapGet("/{projectId:int}", (int projectId, ProjectService service, CancellationToken ct) =>
            service.GetAsync(projectId, ct));

        projects.MapPost("/", async (CreateProjectRequest request, ProjectService service, CancellationToken ct) =>
        {
            var project = await service.CreateAsync(request, ct);
            return Results.Created($"/api/projects/{project.Id}", project);
        });

        projects.MapPut("/{projectId:int}", (int projectId, UpdateProjectRequest request, ProjectService service, CancellationToken ct) =>
            service.UpdateAsync(projectId, request, ct));

        projects.MapPost("/{projectId:int}/archive", async (int projectId, ProjectService service, CancellationToken ct) =>
        {
            await service.ArchiveAsync(projectId, ct);
            return Results.NoContent();
        });

        projects.MapPost("/{projectId:int}/unarchive", async (int projectId, ProjectService service, CancellationToken ct) =>
        {
            await service.UnarchiveAsync(projectId, ct);
            return Results.NoContent();
        });

        projects.MapDelete("/{projectId:int}", async (int projectId, ProjectService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(projectId, ct);
            return Results.NoContent();
        });

        return api;
    }
}
