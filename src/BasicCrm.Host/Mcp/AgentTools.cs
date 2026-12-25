using System.ComponentModel;
using BasicCrm.Host.Assistant;
using BasicCrm.Service.Agents;
using BasicCrm.Service.Common;
using ModelContextProtocol.Server;

namespace BasicCrm.Host.Mcp;

/// <summary>
/// Deixa o chat embutido criar e ajustar agentes. Agentes externos (chave de API) só os listam: uma tarefa
/// salva roda depois com a conta do Claude do usuário, então só quem está na tela pode escrevê-la.
/// Rodar continua sendo só pelo botão.
/// </summary>
[McpServerToolType]
public static class AgentTools
{
    private const string PromptDescription =
        "A tarefa completa, autossuficiente (roda sem conversa). Use {{nome do campo}} para o que muda a cada execução, como {{cidade}}.";

    [McpServerTool(Name = "list_agents", ReadOnly = true, Idempotent = true)]
    [Description("Lista os agentes salvos (tarefas disparadas por botão na tela Agentes), com a tarefa, os campos e a última execução.")]
    public static Task<IReadOnlyList<AgentDto>> ListAgents(AgentService agents, CancellationToken cancellationToken = default) =>
        agents.ListAsync(cancellationToken);

    [McpServerTool(Name = "create_agent")]
    [Description("Cria um agente: uma tarefa salva que o usuário roda pela tela Agentes, preenchendo os campos {{...}}.")]
    public static Task<AgentDto> CreateAgent(
        AgentService agents,
        IHttpContextAccessor httpContextAccessor,
        [Description("Nome curto do botão (ex.: Pesquisar leads).")] string name,
        [Description(PromptDescription)] string prompt,
        [Description("Uma frase sobre o que ele faz.")] string? description = null,
        [Description("Projeto em que o agente trabalha, se houver.")] int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureBuiltInAssistant(httpContextAccessor);
        return agents.CreateAsync(new SaveAgentRequest(name, description, prompt, projectId), cancellationToken);
    }

    [McpServerTool(Name = "update_agent", Idempotent = true)]
    [Description("Altera um agente existente. Envie todos os campos, como devem ficar.")]
    public static Task<AgentDto> UpdateAgent(
        AgentService agents,
        IHttpContextAccessor httpContextAccessor,
        int agentId,
        string name,
        [Description(PromptDescription)] string prompt,
        string? description = null,
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureBuiltInAssistant(httpContextAccessor);
        return agents.UpdateAsync(agentId, new SaveAgentRequest(name, description, prompt, projectId), cancellationToken);
    }

    private static void EnsureBuiltInAssistant(IHttpContextAccessor httpContextAccessor)
    {
        if (!AssistantAccessToken.IsAssistantRequest(httpContextAccessor.HttpContext))
            throw new BusinessRuleException("Agentes só podem ser criados ou alterados pelo Assistente do Basic CRM ou pela tela.");
    }
}
