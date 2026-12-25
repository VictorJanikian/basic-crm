using System.ComponentModel;
using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Host.Assistant;
using BasicCrm.Service.Contacts;
using BasicCrm.Service.Interactions;
using BasicCrm.Service.Projects;
using ModelContextProtocol.Server;

namespace BasicCrm.Host.Mcp;

public record AgentMessage(
    [property: Description("Quem enviou: Me (o dono do CRM) ou Contact (o contato).")] MessageSender Sender,
    [property: Description("Texto da mensagem.")] string Text,
    [property: Description("Horário local do envio, se conhecido (ex.: 2026-12-23T14:30).")] DateTime? SentAt = null);

public record ContactWithHistory(ContactDto Contact, ContactHistoryDto History);

[McpServerToolType]
public static class CrmTools
{
    private const string UnknownAgentSource = "Agente (MCP)";

    [McpServerTool(Name = "list_projects", ReadOnly = true, Idempotent = true)]
    [Description("Lista os projetos do CRM (ex.: Lila, Sites Advocacia), com o total de contatos de cada um.")]
    public static Task<IReadOnlyList<ProjectSummaryDto>> ListProjects(
        ProjectService projects,
        [Description("Incluir projetos arquivados.")] bool includeArchived = false,
        CancellationToken cancellationToken = default) =>
        projects.ListAsync(includeArchived, cancellationToken);

    [McpServerTool(Name = "get_project", ReadOnly = true, Idempotent = true)]
    [Description("Mostra um projeto com as etapas do funil (em ordem; IsExit marca etapas de saída, como Perdido) e os campos personalizados (Key, tipo, opções e se é obrigatório).")]
    public static Task<ProjectDetailDto> GetProject(
        ProjectService projects,
        [Description("Id do projeto, vindo de list_projects.")] int projectId,
        CancellationToken cancellationToken = default) =>
        projects.GetAsync(projectId, cancellationToken);

    [McpServerTool(Name = "search_contacts", ReadOnly = true, Idempotent = true)]
    [Description("Busca contatos por nome, empresa, e-mail, Instagram, origem ou telefone, sem diferenciar maiúsculas nem acentos (telefones são comparados só pelos dígitos). Sem texto, lista os mais recentes. Use antes de add_contact para não criar duplicados.")]
    public static Task<IReadOnlyList<ContactSearchResultDto>> SearchContacts(
        ContactService contacts,
        [Description("Texto a procurar. Todas as palavras precisam aparecer.")] string? query = null,
        [Description("Limitar a um projeto.")] int? projectId = null,
        [Description("Limitar a uma etapa do funil.")] int? stageId = null,
        [Description("Máximo de resultados (1 a 100).")] int limit = 20,
        CancellationToken cancellationToken = default) =>
        contacts.SearchAsync(new ContactSearchRequest(query, projectId, stageId, limit), cancellationToken);

    [McpServerTool(Name = "get_contact", ReadOnly = true, Idempotent = true)]
    [Description("Mostra um contato com o histórico: interações (com as mensagens) e mudanças de etapa, das mais recentes para as mais antigas.")]
    public static async Task<ContactWithHistory> GetContact(
        ContactService contacts,
        InteractionService interactions,
        int contactId,
        CancellationToken cancellationToken = default)
    {
        var contact = await contacts.FindByIdAsync(contactId, cancellationToken);
        var history = await interactions.GetHistoryAsync(contact.ProjectId, contactId, cancellationToken);
        return new ContactWithHistory(contact, history);
    }

    [McpServerTool(Name = "add_contact")]
    [Description("Cria um contato num projeto. Sem stageId, ele entra na primeira etapa do funil. Sem source, a origem fica registrada como o agente que criou.")]
    public static Task<ContactDto> AddContact(
        ContactService contacts,
        McpServer server,
        IHttpContextAccessor httpContextAccessor,
        int projectId,
        string name,
        string? company = null,
        string? phone = null,
        string? email = null,
        [Description("Usuário do Instagram, com ou sem @, ou o link do perfil.")] string? instagram = null,
        [Description("De onde veio o contato (ex.: Indicação, Instagram).")] string? source = null,
        string? notes = null,
        [Description("Valores dos campos personalizados, pela Key de get_project (ex.: {\"area\": \"Família\"}). Datas em AAAA-MM-DD; Bool como true/false.")]
        Dictionary<string, JsonElement>? customFields = null,
        [Description("Etapa inicial, se não for a primeira.")] int? stageId = null,
        CancellationToken cancellationToken = default) =>
        contacts.CreateAsync(
            projectId,
            new CreateContactRequest(name, company, phone, email, instagram, source ?? AgentSource(server, httpContextAccessor.HttpContext), notes, customFields, stageId),
            cancellationToken);

    [McpServerTool(Name = "update_contact", Idempotent = true)]
    [Description("Altera só os dados informados de um contato. Texto vazio (\"\") apaga um campo. Em customFields, só as chaves enviadas mudam; null apaga o valor.")]
    public static async Task<ContactDto> UpdateContact(
        ContactService contacts,
        int contactId,
        string? name = null,
        string? company = null,
        string? phone = null,
        string? email = null,
        string? instagram = null,
        string? source = null,
        string? notes = null,
        Dictionary<string, JsonElement>? customFields = null,
        CancellationToken cancellationToken = default)
    {
        var contact = await contacts.FindByIdAsync(contactId, cancellationToken);
        var patch = new ContactPatch(name, company, phone, email, instagram, source, notes, customFields);
        return await contacts.PatchAsync(contact.ProjectId, contactId, patch, cancellationToken);
    }

    [McpServerTool(Name = "move_contact_stage", Idempotent = true)]
    [Description("Move um contato para outra etapa do funil do projeto dele. A mudança fica no histórico.")]
    public static async Task<ContactDto> MoveContactStage(
        ContactService contacts,
        int contactId,
        [Description("Id da etapa de destino, vindo de get_project.")] int stageId,
        CancellationToken cancellationToken = default)
    {
        var contact = await contacts.FindByIdAsync(contactId, cancellationToken);
        return await contacts.MoveToStageAsync(contact.ProjectId, contactId, new MoveContactStageRequest(stageId), cancellationToken);
    }

    [McpServerTool(Name = "add_interaction")]
    [Description("Registra uma interação com o contato: um resumo, as mensagens trocadas, ou os dois.")]
    public static async Task<InteractionDto> AddInteraction(
        ContactService contacts,
        InteractionService interactions,
        int contactId,
        InteractionChannel channel,
        string? summary = null,
        IReadOnlyList<AgentMessage>? messages = null,
        [Description("Horário local da interação (ex.: 2026-12-23T14:30). Sem ele, vale o da primeira mensagem ou agora.")]
        DateTime? occurredAt = null,
        CancellationToken cancellationToken = default)
    {
        var contact = await contacts.FindByIdAsync(contactId, cancellationToken);
        var request = new CreateInteractionRequest(
            channel,
            occurredAt,
            summary,
            Messages: messages?.Select(m => new MessageInput(m.Sender, m.SentAt, m.Text)).ToList());
        return await interactions.CreateAsync(contact.ProjectId, contactId, request, cancellationToken);
    }

    private static string AgentSource(McpServer server, HttpContext? httpContext)
    {
        if (AssistantAccessToken.IsAssistantRequest(httpContext)) return AssistantAccessToken.ContactSource;

        var client = server.ClientInfo;
        var name = client?.Title ?? client?.Name;
        return string.IsNullOrWhiteSpace(name) ? UnknownAgentSource : $"Agente: {name}";
    }
}
