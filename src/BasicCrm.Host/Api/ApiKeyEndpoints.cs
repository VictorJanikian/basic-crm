using BasicCrm.Service.ApiKeys;

namespace BasicCrm.Host.Api;

public static class ApiKeyEndpoints
{
    public static RouteGroupBuilder MapApiKeyEndpoints(this RouteGroupBuilder api)
    {
        var apiKey = api.MapGroup("/api-key").WithTags("ApiKey");

        apiKey.MapGet("/", (ApiKeyService service, CancellationToken ct) => service.GetStatusAsync(ct));

        apiKey.MapPost("/", (ApiKeyService service, CancellationToken ct) => service.GenerateAsync(ct));

        apiKey.MapDelete("/", async (ApiKeyService service, CancellationToken ct) =>
        {
            await service.RevokeAsync(ct);
            return Results.NoContent();
        });

        return api;
    }
}
