using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BasicCrm.Service.Common;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace BasicCrm.Host.Mcp;

public static class McpSetup
{
    private const string Instructions = """
        Basic CRM: CRM local de contatos comerciais e parcerias, organizados em projetos.
        Cada projeto tem seu funil de etapas e seus campos personalizados; consulte get_project antes de criar
        ou mover contatos. Procure com search_contacts antes de add_contact para não duplicar.
        Horários de interações e mensagens são no horário local de quem usa o CRM.
        """;

    public static IServiceCollection AddCrmMcpServer(this IServiceCollection services)
    {
        var jsonOptions = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
        {
            Converters = { new JsonStringEnumConverter() },
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        services.AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = "basic-crm", Title = "Basic CRM", Version = "1.0.0" };
                options.ServerInstructions = Instructions;
            })
            .WithHttpTransport()
            .WithTools([typeof(CrmTools), typeof(AgentTools)], jsonOptions)
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellationToken) =>
            {
                try
                {
                    return await next(context, cancellationToken);
                }
                catch (Exception exception) when (exception is BusinessRuleException or NotFoundException)
                {
                    throw new McpException(exception.Message);
                }
            }));

        return services;
    }
}
