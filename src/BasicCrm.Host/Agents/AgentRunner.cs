using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Host.Assistant;
using BasicCrm.Service.Agents;
using BasicCrm.Service.Common;

namespace BasicCrm.Host.Agents;

public record AgentRunView(AgentRunSummaryDto Run, string Prompt, IReadOnlyList<AssistantEntry> Transcript);

/// <summary>
/// Roda cada execução de agente num Claude Code próprio, separado do chat: manda a tarefa, acompanha até o
/// fim e grava o resultado. Enquanto roda, a conversa fica em memória para a tela acompanhar.
/// </summary>
public sealed class AgentRunner(ClaudeLauncher launcher, IServiceScopeFactory scopeFactory, ILogger<AgentRunner> logger) : IAsyncDisposable
{
    private const int MaxConcurrentRuns = 3;
    private static readonly JsonSerializerOptions TranscriptJson = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<int, LiveRun> liveRuns = new();

    private sealed class LiveRun(Process process)
    {
        public Process Process { get; } = process;
        public AssistantTranscript Transcript { get; } = new();
        public volatile bool Cancelled;
        public volatile bool Finished;
        public string? Error;
    }

    public async Task<AgentRunView> StartAsync(int agentId, IReadOnlyDictionary<string, string>? inputs, CancellationToken cancellationToken)
    {
        if (!launcher.IsAvailable) throw new BusinessRuleException("O Claude Code não foi encontrado neste computador.");
        if (liveRuns.Count >= MaxConcurrentRuns)
            throw new BusinessRuleException($"Já há {MaxConcurrentRuns} agentes rodando. Espere um terminar.");

        StartedAgentRun started;
        await using (var scope = scopeFactory.CreateAsyncScope())
            started = await scope.ServiceProvider.GetRequiredService<AgentService>().StartRunAsync(agentId, inputs, cancellationToken);

        Process process;
        try
        {
            process = launcher.Start(AssistantInstructions.TaskSystemPrompt(started.AgentName));
        }
        catch (Exception exception)
        {
            await FinishAsync(started.RunId, AgentRunStatus.Failed, null, exception.Message);
            throw;
        }

        var live = new LiveRun(process);
        live.Transcript.AddUserMessage(started.Prompt);
        liveRuns[started.RunId] = live;
        ClaudeLauncher.SendUserMessage(process, AssistantInstructions.TaskMessage(started.Prompt, started.ProjectId));
        _ = Task.Run(() => FollowAsync(started.RunId, live));

        return await GetAsync(started.RunId, cancellationToken);
    }

    public async Task<AgentRunView> GetAsync(int runId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AgentService>().GetRunAsync(runId, cancellationToken);
        var transcript = liveRuns.TryGetValue(runId, out var live)
            ? live.Transcript.Snapshot()
            : stored.Transcript is null ? [] : JsonSerializer.Deserialize<List<AssistantEntry>>(stored.Transcript, TranscriptJson) ?? [];
        return new AgentRunView(stored.Run, stored.Prompt, transcript);
    }

    public bool Cancel(int runId)
    {
        if (!liveRuns.TryGetValue(runId, out var live)) return false;
        live.Cancelled = true;
        Kill(live.Process);
        return true;
    }

    public ValueTask DisposeAsync()
    {
        foreach (var live in liveRuns.Values) Kill(live.Process);
        return ValueTask.CompletedTask;
    }

    private async Task FollowAsync(int runId, LiveRun live)
    {
        try
        {
            while (await live.Process.StandardOutput.ReadLineAsync() is { } line)
            {
                foreach (var @event in ClaudeOutputParser.Parse(line))
                {
                    live.Transcript.Apply(@event);
                    if (@event.Type != AssistantEventType.Done) continue;

                    live.Finished = true;
                    live.Error = @event.Error;
                    // A tarefa acabou: fechar a entrada faz o Claude Code encerrar.
                    live.Process.StandardInput.Close();
                }
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            logger.LogDebug(exception, "Leitura da saída do agente {RunId} interrompida.", runId);
        }

        var (status, error) = live switch
        {
            { Cancelled: true } => (AgentRunStatus.Cancelled, (string?)null),
            { Finished: true, Error: null } => (AgentRunStatus.Succeeded, null),
            { Finished: true } => (AgentRunStatus.Failed, live.Error),
            _ => (AgentRunStatus.Failed, "O Claude Code encerrou antes de terminar a tarefa."),
        };

        await FinishAsync(runId, status, JsonSerializer.Serialize(live.Transcript.Snapshot(), TranscriptJson), error);
        liveRuns.TryRemove(runId, out _);
        live.Process.Dispose();
    }

    private async Task FinishAsync(int runId, AgentRunStatus status, string? transcript, string? error)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AgentService>().FinishRunAsync(runId, status, transcript, error);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ao fechar o programa o banco pode já não estar disponível; a execução fica como interrompida na próxima abertura.
            logger.LogWarning(exception, "Não foi possível gravar o fim da execução {RunId}.", runId);
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
    }
}
