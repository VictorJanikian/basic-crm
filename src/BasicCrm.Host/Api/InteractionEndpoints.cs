using BasicCrm.Service.Interactions;

namespace BasicCrm.Host.Api;

public static class InteractionEndpoints
{
    public static RouteGroupBuilder MapInteractionEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/conversations/preview", (PreviewConversationRequest request, InteractionService service, CancellationToken ct) =>
            service.PreviewAsync(request, ct)).WithTags("Interactions");

        api.MapGet("/projects/{projectId:int}/interactions/recent", (int projectId, InteractionService service, CancellationToken ct) =>
            service.ListRecentAsync(projectId, ct)).WithTags("Interactions");

        api.MapGet("/projects/{projectId:int}/contacts/{contactId:int}/history", (int projectId, int contactId, InteractionService service, CancellationToken ct) =>
            service.GetHistoryAsync(projectId, contactId, ct)).WithTags("Interactions");

        var interactions = api.MapGroup("/projects/{projectId:int}/contacts/{contactId:int}/interactions").WithTags("Interactions");

        interactions.MapGet("/", (int projectId, int contactId, InteractionService service, CancellationToken ct) =>
            service.ListAsync(projectId, contactId, ct));

        interactions.MapPost("/", async (int projectId, int contactId, CreateInteractionRequest request, InteractionService service, CancellationToken ct) =>
        {
            var interaction = await service.CreateAsync(projectId, contactId, request, ct);
            return Results.Created($"/api/projects/{projectId}/contacts/{contactId}/interactions/{interaction.Id}", interaction);
        });

        interactions.MapPut("/{interactionId:int}", (int projectId, int contactId, int interactionId, UpdateInteractionRequest request, InteractionService service, CancellationToken ct) =>
            service.UpdateAsync(projectId, contactId, interactionId, request, ct));

        interactions.MapDelete("/{interactionId:int}", async (int projectId, int contactId, int interactionId, InteractionService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(projectId, contactId, interactionId, ct);
            return Results.NoContent();
        });

        return api;
    }
}
