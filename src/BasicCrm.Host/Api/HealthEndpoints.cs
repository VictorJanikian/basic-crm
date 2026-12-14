namespace BasicCrm.Host.Api;

public static class HealthEndpoints
{
    public static RouteGroupBuilder MapHealthEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/health", () => Results.Ok(new { status = "ok", version = typeof(HealthEndpoints).Assembly.GetName().Version?.ToString() }));
        return api;
    }
}
