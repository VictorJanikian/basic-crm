using BasicCrm.Host.Security;
using BasicCrm.Service.ApiKeys;

namespace BasicCrm.Host.Api;

public static class ApiKeyEndpoints
{
    public static RouteGroupBuilder MapApiKeyEndpoints(this RouteGroupBuilder api)
    {
        var apiKey = api.MapGroup("/api-key")
            .WithTags("ApiKey")
            .AddEndpointFilter(async (context, next) => ApiAccessGuard.AccessedWithApiKey(context.HttpContext)
                ? Results.Problem(
                    title: "Acesso negado",
                    detail: "A chave de API só pode ser gerenciada pela tela do Basic CRM.",
                    statusCode: StatusCodes.Status403Forbidden)
                : await next(context));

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
