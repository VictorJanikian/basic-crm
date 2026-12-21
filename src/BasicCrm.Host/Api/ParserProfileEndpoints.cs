using BasicCrm.Service.ChatParsing;

namespace BasicCrm.Host.Api;

public static class ParserProfileEndpoints
{
    public static RouteGroupBuilder MapParserProfileEndpoints(this RouteGroupBuilder api)
    {
        var profiles = api.MapGroup("/parser-profiles").WithTags("Parser profiles");

        profiles.MapGet("/", (ParserProfileService service, CancellationToken ct) => service.ListAsync(ct));

        profiles.MapPost("/", async (ParserProfileInput input, ParserProfileService service, CancellationToken ct) =>
        {
            var profile = await service.CreateAsync(input, ct);
            return Results.Created($"/api/parser-profiles/{profile.Id}", profile);
        });

        profiles.MapPut("/{profileId:int}", (int profileId, ParserProfileInput input, ParserProfileService service, CancellationToken ct) =>
            service.UpdateAsync(profileId, input, ct));

        profiles.MapPost("/{profileId:int}/restore-default", (int profileId, ParserProfileService service, CancellationToken ct) =>
            service.RestoreDefaultAsync(profileId, ct));

        profiles.MapDelete("/{profileId:int}", async (int profileId, ParserProfileService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(profileId, ct);
            return Results.NoContent();
        });

        profiles.MapPut("/order", (ReorderParserProfilesRequest request, ParserProfileService service, CancellationToken ct) =>
            service.ReorderAsync(request, ct));

        profiles.MapPost("/test", (TestParserProfileRequest request, ParserProfileService service, CancellationToken ct) =>
            service.TestAsync(request, ct));

        return api;
    }
}
