using System.Security.Cryptography;
using System.Text;

namespace BasicCrm.Host.Assistant;

/// <summary>
/// Credencial do assistente embutido para o servidor MCP. Nasce a cada execução do programa e só existe em
/// memória e no arquivo de configuração entregue ao Claude Code, assim o chat funciona sem o usuário
/// precisar gerar uma chave de API.
/// </summary>
public sealed class AssistantAccessToken
{
    public const string ContactSource = "Assistente do Basic CRM";
    private const string RequestMarker = "BasicCrm.AssistantRequest";

    public string Value { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public bool Matches(string? presented) =>
        presented is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(presented), Encoding.UTF8.GetBytes(Value));

    public static void MarkRequest(HttpContext context) => context.Items[RequestMarker] = true;

    public static bool IsAssistantRequest(HttpContext? context) => context?.Items.ContainsKey(RequestMarker) == true;
}
