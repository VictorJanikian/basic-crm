using BasicCrm.Service.Settings;

namespace BasicCrm.Host.Api;

public static class SettingsEndpoints
{
    public static RouteGroupBuilder MapSettingsEndpoints(this RouteGroupBuilder api)
    {
        var settings = api.MapGroup("/settings").WithTags("Settings");

        settings.MapGet("/my-names", (SettingsService service, CancellationToken ct) => service.GetMyNamesAsync(ct));

        settings.MapPut("/my-names", (MyNamesDto request, SettingsService service, CancellationToken ct) =>
            service.UpdateMyNamesAsync(request, ct));

        return api;
    }
}
