using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using BasicCrm.Service.Common;

namespace BasicCrm.Host.Assistant;

/// <summary>
/// O chat da tela conversa com um Claude Code em segundo plano (ver <see cref="ClaudeLauncher"/>). O processo
/// fica vivo entre as mensagens, porque é ele que guarda o contexto da conversa.
/// </summary>
public sealed class AssistantSession(ClaudeLauncher launcher, ILogger<AssistantSession> logger) : IAsyncDisposable
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    private readonly AssistantTranscript transcript = new();
    private readonly SemaphoreSlim turnGate = new(1, 1);
    private readonly Lock sync = new();

    private Process? process;
    private Task? outputReader;
    private Channel<AssistantEvent>? currentTurn;

    public AssistantStateDto GetState()
    {
        var unavailableReason = !launcher.IsAvailable
            ? "O Claude Code não foi encontrado neste computador. Instale-o e entre com a sua conta (comando claude no terminal) para usar o assistente."
            : null;
        return new AssistantStateDto(unavailableReason is null, unavailableReason, turnGate.CurrentCount == 0, transcript.Snapshot());
    }

    /// <summary>
    /// Envia a mensagem e devolve os eventos da resposta. Se a tela fechar no meio, a resposta continua
    /// e fica guardada na conversa.
    /// </summary>
    public IAsyncEnumerable<AssistantEvent> Send(AssistantMessageRequest request, CancellationToken cancellationToken)
    {
        var text = request.Text.Trim();
        if (text.Length == 0) throw new BusinessRuleException("Escreva uma mensagem.");
        if (!turnGate.Wait(0)) throw new BusinessRuleException("O assistente ainda está respondendo. Espere terminar ou clique em parar.");

        try
        {
            var running = EnsureStarted();
            var turn = Channel.CreateUnbounded<AssistantEvent>();
            lock (sync) currentTurn = turn;

            transcript.AddUserMessage(text);
            ClaudeLauncher.SendUserMessage(running, WithScreenContext(text, request));
            return ReadTurn(turn, cancellationToken);
        }
        catch
        {
            lock (sync) currentTurn = null;
            turnGate.Release();
            throw;
        }
    }

    public void Interrupt()
    {
        Process? running;
        lock (sync) running = currentTurn is null ? null : process;
        if (running is null) return;

        ClaudeLauncher.Send(running, new
        {
            type = "control_request",
            request_id = Guid.NewGuid().ToString("N"),
            request = new { subtype = "interrupt" },
        });
    }

    public async Task ResetAsync()
    {
        await StopProcessAsync();
        transcript.Clear();
    }

    public async ValueTask DisposeAsync() => await StopProcessAsync();

    private static async IAsyncEnumerable<AssistantEvent> ReadTurn(
        Channel<AssistantEvent> turn, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var @event in turn.Reader.ReadAllAsync(cancellationToken))
            yield return @event;
    }

    private static string WithScreenContext(string text, AssistantMessageRequest request)
    {
        var parts = new List<string>();
        if (request.ProjectId is { } projectId) parts.Add($"projeto aberto: id {projectId}");
        if (request.ContactId is { } contactId) parts.Add($"contato aberto: id {contactId}");
        return parts.Count == 0 ? text : $"{text}\n\n<tela>{string.Join("; ", parts)}</tela>";
    }

    private Process EnsureStarted()
    {
        lock (sync)
        {
            if (process is { HasExited: false }) return process;

            var started = launcher.Start(AssistantInstructions.ChatSystemPrompt);
            process = started;
            outputReader = Task.Run(() => ReadOutputAsync(started));
            return started;
        }
    }

    private async Task ReadOutputAsync(Process source)
    {
        try
        {
            while (await source.StandardOutput.ReadLineAsync() is { } line)
                foreach (var @event in ClaudeOutputParser.Parse(line))
                    Publish(@event);
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            logger.LogDebug(exception, "Leitura da saída do assistente interrompida.");
        }

        Publish(AssistantEvent.Done("O assistente foi encerrado. Envie a mensagem de novo para começar outra sessão."), onlyDuringTurn: true);
        lock (sync)
        {
            if (process == source) process = null;
        }
    }

    private void Publish(AssistantEvent @event, bool onlyDuringTurn = false)
    {
        Channel<AssistantEvent>? turn;
        lock (sync)
        {
            turn = currentTurn;
            if (turn is null && onlyDuringTurn) return;
            if (@event.Type == AssistantEventType.Done) currentTurn = null;
        }

        transcript.Apply(@event);
        if (turn is null) return;

        turn.Writer.TryWrite(@event);
        if (@event.Type != AssistantEventType.Done) return;

        turn.Writer.TryComplete();
        turnGate.Release();
    }

    private async Task StopProcessAsync()
    {
        Process? running;
        Task? reader;
        lock (sync)
        {
            running = process;
            reader = outputReader;
        }
        if (running is null) return;

        try
        {
            if (!running.HasExited) running.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }

        if (reader is not null) await reader.WaitAsync(ShutdownTimeout).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        running.Dispose();
    }
}
