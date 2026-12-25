using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Common;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace BasicCrm.Host.Assistant;

/// <summary>
/// O chat da tela conversa com um Claude Code rodando em segundo plano, com a conta já logada neste
/// computador. O processo fica vivo entre as mensagens (é ele que guarda o contexto da conversa) e
/// nasce sem nenhuma ferramenta própria: nada de arquivos, terminal ou web, só os servidores MCP do
/// Basic CRM e do Chrome DevTools, e sem as configurações do usuário (hooks, plugins, outros MCPs).
/// </summary>
public sealed class AssistantSession(
    AssistantOptions options,
    AssistantAccessToken accessToken,
    DatabaseOptions databaseOptions,
    IServer server,
    ILogger<AssistantSession> logger) : IAsyncDisposable
{
    private const string CrmServerName = "basic-crm";
    private const string ChromeServerName = "chrome-devtools";
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Só o necessário para navegar, ler e preencher páginas. Ficam de fora, entre outras, upload_file (lê
    /// arquivos do disco), gravação de tela e as ferramentas de console, rede e DevTools.
    /// </summary>
    private static readonly string[] AllowedBrowserTools =
    [
        "new_page", "navigate_page", "list_pages", "select_page", "close_page", "wait_for",
        "take_snapshot", "take_screenshot", "click", "hover", "fill", "fill_form", "type_text", "press_key", "handle_dialog",
    ];

    /// <summary>
    /// O Chrome do assistente não alcança o próprio Basic CRM: lá ele seria tratado como a tela (Sec-Fetch-Site
    /// same-origin) e poderia, por exemplo, gerar uma chave de API ou restaurar um backup. Outros nomes que
    /// apontem para esta máquina são barrados pelo AllowedHosts do servidor.
    /// </summary>
    private static readonly string[] BlockedBrowserUrls =
        // No URLPattern os dois-pontos do IPv6 precisam de escape.
        [
            "*://localhost:*/*", "*://localhost.:*/*", "*://*.localhost:*/*", "*://*.localhost.:*/*",
            "*://127.0.0.1:*/*", @"*://[\:\:1]:*/*", @"*://[\:\:]:*/*", "*://0.0.0.0:*/*",
        ];

    private readonly AssistantTranscript transcript = new();
    private readonly SemaphoreSlim turnGate = new(1, 1);
    private readonly Lock sync = new();

    private Process? process;
    private Task? outputReader;
    private Channel<AssistantEvent>? currentTurn;

    public AssistantStateDto GetState()
    {
        var unavailableReason = ClaudeCli.Locate(options) is null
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
            WriteLine(running, new
            {
                type = "user",
                message = new { role = "user", content = WithScreenContext(text, request) },
            });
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

        WriteLine(running, new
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

            var claudePath = ClaudeCli.Locate(options)
                ?? throw new BusinessRuleException("O Claude Code não foi encontrado neste computador.");
            var workFolder = Directory.CreateDirectory(Path.Combine(databaseOptions.DataDirectory, "assistente")).FullName;
            var mcpConfigPath = Path.Combine(workFolder, "mcp.json");
            var browserFolder = Directory.CreateDirectory(Path.Combine(workFolder, "navegador")).FullName;
            File.WriteAllText(mcpConfigPath, JsonSerializer.Serialize(McpConfig(browserFolder)));

            var started = Process.Start(StartInfo(claudePath, workFolder, mcpConfigPath))
                ?? throw new BusinessRuleException("Não foi possível iniciar o Claude Code.");
            process = started;
            outputReader = Task.Run(() => ReadOutputAsync(started));
            _ = Task.Run(() => LogErrorsAsync(started));
            return started;
        }
    }

    private ProcessStartInfo StartInfo(string claudePath, string workFolder, string mcpConfigPath)
    {
        var isCmdScript = claudePath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
        var startInfo = new ProcessStartInfo(isCmdScript ? "cmd.exe" : claudePath)
        {
            WorkingDirectory = workFolder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardInputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };
        if (isCmdScript)
        {
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add(claudePath);
        }

        string[] arguments =
        [
            "--print",
            "--input-format", "stream-json",
            "--output-format", "stream-json",
            "--verbose",
            "--include-partial-messages",
            "--tools", "",
            "--strict-mcp-config",
            "--mcp-config", mcpConfigPath,
            "--setting-sources", "",
            "--disable-slash-commands",
            "--permission-mode", "dontAsk",
            "--permission-prompts", "none",
            "--no-session-persistence",
            "--system-prompt", AssistantInstructions.SystemPrompt,
        ];
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
        startInfo.ArgumentList.Add("--allowedTools");
        startInfo.ArgumentList.Add($"mcp__{CrmServerName}");
        foreach (var tool in AllowedBrowserTools) startInfo.ArgumentList.Add($"mcp__{ChromeServerName}__{tool}");
        if (!string.IsNullOrWhiteSpace(options.Model))
        {
            startInfo.ArgumentList.Add("--model");
            startInfo.ArgumentList.Add(options.Model);
        }

        // Variáveis herdadas de uma sessão do Claude Code (quando o programa é aberto a partir de uma) fariam
        // o novo processo se comportar como sessão filha daquela.
        var inherited = startInfo.Environment.Keys
            .Where(key => key.StartsWith("CLAUDE", StringComparison.OrdinalIgnoreCase) && !key.Equals("CLAUDE_CONFIG_DIR", StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var key in inherited) startInfo.Environment.Remove(key);

        return startInfo;
    }

    private object McpConfig(string browserFolder) => new Dictionary<string, object>
    {
        ["mcpServers"] = new Dictionary<string, object>
        {
            [CrmServerName] = new
            {
                type = "http",
                url = $"{ServerAddress()}/mcp",
                headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {accessToken.Value}" },
            },
            [ChromeServerName] = new
            {
                command = "cmd.exe",
                args = BrowserServerArguments(browserFolder),
            },
        },
    };

    private string[] BrowserServerArguments(string browserFolder) =>
    [
        "/c", "npx", "-y", options.ChromeDevToolsPackage,
        // Perfil temporário, sem cookies nem contas do Chrome do usuário.
        "--isolated",
        "--fileNavigations=false",
        "--javascriptEvaluation=false",
        "--no-category-emulation",
        "--no-category-performance",
        "--no-category-memory",
        "--no-usage-statistics",
        // Capturas de tela salvas em arquivo só podem ir para esta pasta.
        "--workspace", browserFolder,
        .. BlockedBrowserUrls.SelectMany(pattern => new[] { "--blockedUrlPattern", pattern }),
    ];

    private string ServerAddress()
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        return (addresses.FirstOrDefault(address => address.Contains("localhost")) ?? addresses.First()).TrimEnd('/');
    }

    private static void WriteLine(Process target, object message)
    {
        target.StandardInput.WriteLine(JsonSerializer.Serialize(message));
        target.StandardInput.Flush();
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

    private async Task LogErrorsAsync(Process source)
    {
        try
        {
            while (await source.StandardError.ReadLineAsync() is { } line)
                logger.LogWarning("Claude Code: {Line}", line);
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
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
