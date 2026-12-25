using BasicCrm.Service.Agents;

namespace BasicCrm.Host.Agents;

public static class AgentEndpoints
{
    public static RouteGroupBuilder MapAgentEndpoints(this RouteGroupBuilder api)
    {
        var agents = api.MapGroup("/agents").WithTags("Agents");

        agents.MapGet("/", (AgentService service, CancellationToken ct) => service.ListAsync(ct));
        agents.MapGet("/{agentId:int}", (int agentId, AgentService service, CancellationToken ct) => service.GetAsync(agentId, ct));
        agents.MapPost("/", (SaveAgentRequest request, AgentService service, CancellationToken ct) => service.CreateAsync(request, ct));
        agents.MapPut("/{agentId:int}", (int agentId, SaveAgentRequest request, AgentService service, CancellationToken ct) =>
            service.UpdateAsync(agentId, request, ct));
        agents.MapDelete("/{agentId:int}", async (int agentId, AgentService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(agentId, ct);
            return Results.NoContent();
        });

        agents.MapPost("/{agentId:int}/runs", (int agentId, StartAgentRunRequest request, AgentRunner runner, CancellationToken ct) =>
            runner.StartAsync(agentId, request.Inputs, ct));
        agents.MapGet("/runs", (int? agentId, int? limit, AgentService service, CancellationToken ct) =>
            service.ListRunsAsync(agentId, limit ?? 30, ct));
        agents.MapGet("/runs/{runId:int}", (int runId, AgentRunner runner, CancellationToken ct) => runner.GetAsync(runId, ct));
        agents.MapPost("/runs/{runId:int}/cancel", (int runId, AgentRunner runner) =>
            runner.Cancel(runId) ? Results.NoContent() : Results.NotFound());

        return api;
    }
}
