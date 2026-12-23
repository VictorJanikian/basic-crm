using BasicCrm.Host.Api;
using BasicCrm.Service.ApiKeys;

namespace BasicCrm.Host.Security;

/// <summary>
/// A própria tela do CRM é reconhecida pelo cabeçalho <c>Sec-Fetch-Site: same-origin</c>, que o
/// navegador põe sozinho e uma página de outro site não consegue imitar. Todo o resto (agentes,
/// scripts, o servidor MCP) precisa da chave de API. Um programa local poderia forjar o cabeçalho,
/// mas ele já teria acesso direto ao arquivo do banco; a proteção é contra sites abertos no navegador
/// e para que o acesso de agentes seja sempre explícito.
/// </summary>
public class ApiAccessGuard(RequestDelegate next)
{
    private const string AccessedWithApiKeyItem = "BasicCrm.AccessedWithApiKey";
    private const string ApiKeyHeader = "X-Api-Key";
    private const string BearerPrefix = "Bearer ";

    public async Task InvokeAsync(HttpContext context, ApiKeyService apiKeys)
    {
        var path = context.Request.Path;
        var isApi = path.StartsWithSegments("/api");
        var isMcp = path.StartsWithSegments("/mcp");

        if ((!isApi && !isMcp) || path.Equals(BackupEndpoints.GoogleCallbackPath, StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (isApi && IsFromTheCrmScreen(context.Request))
        {
            await next(context);
            return;
        }

        if (!await apiKeys.IsValidAsync(PresentedKey(context.Request), context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Chave de API ausente ou inválida",
                detail = "Gere uma chave em Configurações → Acesso para agentes e envie no cabeçalho Authorization: Bearer <chave>.",
            });
            return;
        }

        context.Items[AccessedWithApiKeyItem] = true;
        await next(context);
    }

    public static bool AccessedWithApiKey(HttpContext context) => context.Items.ContainsKey(AccessedWithApiKeyItem);

    private static bool IsFromTheCrmScreen(HttpRequest request) =>
        request.Headers["Sec-Fetch-Site"] == "same-origin";

    private static string? PresentedKey(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return authorization[BearerPrefix.Length..];

        var apiKey = request.Headers[ApiKeyHeader].ToString();
        return apiKey.Length > 0 ? apiKey : null;
    }
}
