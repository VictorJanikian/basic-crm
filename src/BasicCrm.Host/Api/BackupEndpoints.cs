using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;
using Google.Apis.Auth.OAuth2.Responses;

namespace BasicCrm.Host.Api;

public static class BackupEndpoints
{
    public const string GoogleCallbackPath = "/api/backup/google/callback";

    public static RouteGroupBuilder MapBackupEndpoints(this RouteGroupBuilder api)
    {
        var backup = api.MapGroup("/backup").WithTags("Backup");

        backup.MapGet("/", (BackupService service, CancellationToken ct) => service.GetOverviewAsync(ct));

        backup.MapPut("/settings", (BackupSettingsDto request, BackupService service, CancellationToken ct) =>
            service.UpdateSettingsAsync(request, ct));

        backup.MapPost("/run", (BackupService service, CancellationToken ct) => service.RunAsync(ct));

        backup.MapGet("/files", (BackupService service, CancellationToken ct) => service.ListAsync(ct));

        backup.MapPost("/restore", (RestoreBackupRequest request, BackupService service, CancellationToken ct) =>
            service.RestoreAsync(request, ct));

        MapGoogleEndpoints(backup.MapGroup("/google"));
        return api;
    }

    private static void MapGoogleEndpoints(RouteGroupBuilder google)
    {
        google.MapGet("/", (IGoogleDriveAccount account, CancellationToken ct) => account.GetStatusAsync(ct));

        google.MapPut("/client", async (GoogleClientRequest request, IGoogleDriveAccount account, CancellationToken ct) =>
        {
            await account.SaveClientSecretsAsync(request.Json, ct);
            return Results.NoContent();
        });

        google.MapDelete("/client", async (IGoogleDriveAccount account, CancellationToken ct) =>
        {
            await account.RemoveClientSecretsAsync(ct);
            return Results.NoContent();
        });

        google.MapPost("/authorize", async (HttpRequest request, IGoogleDriveAccount account, CancellationToken ct) =>
        {
            var redirectUri = $"{request.Scheme}://{request.Host}{GoogleCallbackPath}";
            return new GoogleAuthorizationDto(await account.StartAuthorizationAsync(redirectUri, ct));
        });

        google.MapGet("/callback", async (string? state, string? code, string? error, IGoogleDriveAccount account, CancellationToken ct) =>
        {
            if (error is not null || state is null || code is null)
                return BackToSettings("error", error == "access_denied" ? "A autorização foi cancelada no Google." : "O Google não autorizou a conexão.");

            try
            {
                await account.CompleteAuthorizationAsync(state, code, ct);
                return BackToSettings("connected");
            }
            catch (Exception exception) when (exception is BusinessRuleException or TokenResponseException)
            {
                return BackToSettings("error", exception.Message);
            }
        });

        google.MapPost("/disconnect", async (IGoogleDriveAccount account, CancellationToken ct) =>
        {
            await account.DisconnectAsync(ct);
            return Results.NoContent();
        });
    }

    private static IResult BackToSettings(string result, string? message = null)
    {
        var query = QueryString.Create(new Dictionary<string, string?> { ["google"] = result, ["message"] = message });
        return Results.Redirect($"/settings{query}");
    }
}

public record GoogleClientRequest(string Json);

public record GoogleAuthorizationDto(string Url);
