using BasicCrm.Service.Contacts;

namespace BasicCrm.Host.Api;

public static class ContactEndpoints
{
    public static RouteGroupBuilder MapContactEndpoints(this RouteGroupBuilder api)
    {
        var contacts = api.MapGroup("/projects/{projectId:int}/contacts").WithTags("Contacts");

        contacts.MapGet("/", (int projectId, ContactService service, CancellationToken ct) =>
            service.ListAsync(projectId, ct));

        contacts.MapGet("/{contactId:int}", (int projectId, int contactId, ContactService service, CancellationToken ct) =>
            service.GetAsync(projectId, contactId, ct));

        contacts.MapPost("/", async (int projectId, CreateContactRequest request, ContactService service, CancellationToken ct) =>
        {
            var contact = await service.CreateAsync(projectId, request, ct);
            return Results.Created($"/api/projects/{projectId}/contacts/{contact.Id}", contact);
        });

        contacts.MapPut("/{contactId:int}", (int projectId, int contactId, ContactInput input, ContactService service, CancellationToken ct) =>
            service.UpdateAsync(projectId, contactId, input, ct));

        contacts.MapDelete("/{contactId:int}", async (int projectId, int contactId, ContactService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(projectId, contactId, ct);
            return Results.NoContent();
        });

        contacts.MapPut("/{contactId:int}/stage", (int projectId, int contactId, MoveContactStageRequest request, ContactService service, CancellationToken ct) =>
            service.MoveToStageAsync(projectId, contactId, request, ct));

        contacts.MapPost("/{contactId:int}/advance", (int projectId, int contactId, ContactService service, CancellationToken ct) =>
            service.AdvanceAsync(projectId, contactId, ct));

        return api;
    }
}
