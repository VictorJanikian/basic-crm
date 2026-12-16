namespace BasicCrm.Host.Security;

/// <summary>
/// A API roda sem autenticação em localhost; sem esta checagem, qualquer site aberto no navegador
/// poderia disparar requisições de escrita "simples" (sem preflight de CORS) contra ela.
/// Clientes fora do navegador (curl, agentes) não enviam Sec-Fetch-Site e passam.
/// </summary>
public class CrossSiteRequestGuard(RequestDelegate next)
{
    private static readonly HashSet<string> SafeMethods = ["GET", "HEAD", "OPTIONS"];
    private static readonly HashSet<string> AllowedFetchSites = ["same-origin", "none"];

    public Task InvokeAsync(HttpContext context)
    {
        var fetchSite = context.Request.Headers["Sec-Fetch-Site"].ToString();
        var isCrossSiteWrite = !SafeMethods.Contains(context.Request.Method)
            && fetchSite.Length > 0
            && !AllowedFetchSites.Contains(fetchSite);

        if (isCrossSiteWrite)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
