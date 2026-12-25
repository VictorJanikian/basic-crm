using System.Diagnostics;
using System.Text;
using System.Text.Json;
using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Common;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace BasicCrm.Host.Assistant;

public enum ClaudeMode
{
    Chat,
    Task,
}

/// <summary>
/// Inicia o Claude Code usado pelo chat e pelos agentes, com a conta já logada neste computador. Ele nasce
/// sem as configurações do usuário (hooks, plugins, outros MCPs) e só com o que serve ao CRM: os MCPs do
/// Basic CRM e do Chrome DevTools e a pesquisa na web. Nada de arquivos, terminal ou programas do computador.
/// </summary>
public sealed class ClaudeLauncher(
    AssistantOptions options,
    AssistantAccessToken accessToken,
    DatabaseOptions databaseOptions,
    IServer server,
    ILogger<ClaudeLauncher> logger)
{
    private const string CrmServerName = "basic-crm";
    private const string ChromeServerName = "chrome-devtools";

    /// <summary>Ferramentas próprias do Claude Code que só falam com a internet.</summary>
    private static readonly string[] BuiltInTools = ["WebSearch", "WebFetch"];

    /// <summary>Tudo do Chrome DevTools menos upload_file, que lê arquivos do disco, e gravação de tela em arquivo.</summary>
    private static readonly string[] AllowedBrowserTools =
    [
        "new_page", "navigate_page", "list_pages", "select_page", "close_page", "wait_for",
        "take_snapshot", "take_screenshot", "click", "hover", "drag", "fill", "fill_form", "type_text", "press_key",
        "handle_dialog", "evaluate_script", "list_network_requests", "get_network_request",
        "list_console_messages", "get_console_message",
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

    /// <summary>
    /// Numa execução de agente ninguém acompanha: se um site o enganasse, ele poderia reescrever a tarefa de um
    /// agente salvo, que rodaria de novo no próximo clique. Criar e editar agentes fica só para o chat.
    /// </summary>
    private static readonly string[] ToolsDeniedInTasks = [$"mcp__{CrmServerName}__create_agent", $"mcp__{CrmServerName}__update_agent"];

    private static readonly Lock FileWriteSync = new();

    public bool IsAvailable => ClaudeCli.Locate(options) is not null;

    public Process Start(ClaudeMode mode)
    {
        var claudePath = ClaudeCli.Locate(options)
            ?? throw new BusinessRuleException("O Claude Code não foi encontrado neste computador.");
        var workFolder = Directory.CreateDirectory(Path.Combine(databaseOptions.DataDirectory, "assistente")).FullName;
        var browserFolder = Directory.CreateDirectory(Path.Combine(workFolder, "navegador")).FullName;
        var mcpConfigPath = WriteIfChanged(Path.Combine(workFolder, "mcp.json"), JsonSerializer.Serialize(McpConfig(browserFolder)));
        // As instruções vão por arquivo, e não na linha de comando, onde um claude.cmd as faria passar pelo cmd.exe.
        var (instructions, fileName) = mode == ClaudeMode.Chat
            ? (AssistantInstructions.ChatSystemPrompt, "instrucoes-chat.txt")
            : (AssistantInstructions.TaskSystemPrompt, "instrucoes-tarefa.txt");
        var instructionsPath = WriteIfChanged(Path.Combine(workFolder, fileName), instructions);

        var process = Process.Start(StartInfo(claudePath, workFolder, mcpConfigPath, instructionsPath, mode))
            ?? throw new BusinessRuleException("Não foi possível iniciar o Claude Code.");
        _ = Task.Run(() => LogErrorsAsync(process));
        return process;
    }

    public static void Send(Process target, object message)
    {
        target.StandardInput.WriteLine(JsonSerializer.Serialize(message));
        target.StandardInput.Flush();
    }

    public static void SendUserMessage(Process target, string text) =>
        Send(target, new { type = "user", message = new { role = "user", content = text } });

    /// <summary>Várias execuções podem começar juntas; o conteúdo é o mesmo, então só a primeira grava.</summary>
    private static string WriteIfChanged(string path, string content)
    {
        lock (FileWriteSync)
        {
            if (!File.Exists(path) || File.ReadAllText(path) != content) File.WriteAllText(path, content);
        }
        return path;
    }

    private ProcessStartInfo StartInfo(string claudePath, string workFolder, string mcpConfigPath, string instructionsPath, ClaudeMode mode)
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
            StandardOutputEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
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
            "--tools", string.Join(',', BuiltInTools),
            "--strict-mcp-config",
            "--mcp-config", mcpConfigPath,
            "--setting-sources", "",
            "--disable-slash-commands",
            "--permission-mode", "dontAsk",
            "--permission-prompts", "none",
            "--no-session-persistence",
            "--system-prompt-file", instructionsPath,
        ];
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
        if (!string.IsNullOrWhiteSpace(options.Model))
        {
            startInfo.ArgumentList.Add("--model");
            startInfo.ArgumentList.Add(options.Model);
        }

        startInfo.ArgumentList.Add("--allowedTools");
        foreach (var tool in BuiltInTools) startInfo.ArgumentList.Add(tool);
        startInfo.ArgumentList.Add($"mcp__{CrmServerName}");
        foreach (var tool in AllowedBrowserTools) startInfo.ArgumentList.Add($"mcp__{ChromeServerName}__{tool}");
        if (mode == ClaudeMode.Task)
        {
            startInfo.ArgumentList.Add("--disallowedTools");
            foreach (var tool in ToolsDeniedInTasks) startInfo.ArgumentList.Add(tool);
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
}
