using System.Net.ServerSentEvents;

namespace BasicCrm.Host.Assistant;

public static class AssistantEndpoints
{
    public static RouteGroupBuilder MapAssistantEndpoints(this RouteGroupBuilder api)
    {
        var assistant = api.MapGroup("/assistant").WithTags("Assistant");

        assistant.MapGet("/", (AssistantSession session) => session.GetState());

        assistant.MapPost("/messages", (AssistantMessageRequest request, AssistantSession session, CancellationToken ct) =>
        {
            var events = session.Send(request, ct);
            return TypedResults.ServerSentEvents(AsSseItems(events));
        });

        assistant.MapPost("/interrupt", (AssistantSession session) =>
        {
            session.Interrupt();
            return Results.NoContent();
        });

        assistant.MapDelete("/", async (AssistantSession session) =>
        {
            await session.ResetAsync();
            return Results.NoContent();
        });

        return api;
    }

    private static async IAsyncEnumerable<SseItem<AssistantEvent>> AsSseItems(IAsyncEnumerable<AssistantEvent> events)
    {
        await foreach (var @event in events)
            yield return new SseItem<AssistantEvent>(@event, @event.Type);
    }

    public static IServiceCollection AddAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration.GetSection(AssistantOptions.SectionName).Get<AssistantOptions>() ?? new AssistantOptions());
        services.AddSingleton<AssistantAccessToken>();
        services.AddHttpContextAccessor();
        services.AddSingleton<ClaudeLauncher>();
        services.AddSingleton<AssistantSession>();
        services.AddSingleton<Agents.AgentRunner>();
        return services;
    }
}
