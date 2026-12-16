using BasicCrm.Service.CustomFields;

namespace BasicCrm.Host.Api;

public static class CustomFieldEndpoints
{
    public static RouteGroupBuilder MapCustomFieldEndpoints(this RouteGroupBuilder api)
    {
        var fields = api.MapGroup("/projects/{projectId:int}/custom-fields").WithTags("Custom fields");

        fields.MapGet("/", (int projectId, CustomFieldService service, CancellationToken ct) =>
            service.ListAsync(projectId, ct));

        fields.MapPost("/", async (int projectId, CreateCustomFieldRequest request, CustomFieldService service, CancellationToken ct) =>
        {
            var field = await service.CreateAsync(projectId, request, ct);
            return Results.Created($"/api/projects/{projectId}/custom-fields/{field.Id}", field);
        });

        fields.MapPut("/{fieldId:int}", (int projectId, int fieldId, UpdateCustomFieldRequest request, CustomFieldService service, CancellationToken ct) =>
            service.UpdateAsync(projectId, fieldId, request, ct));

        fields.MapDelete("/{fieldId:int}", async (int projectId, int fieldId, CustomFieldService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(projectId, fieldId, ct);
            return Results.NoContent();
        });

        return api;
    }
}
