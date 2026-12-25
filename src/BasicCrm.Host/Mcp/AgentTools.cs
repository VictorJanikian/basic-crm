using System.ComponentModel;
using BasicCrm.Service.Agents;
using ModelContextProtocol.Server;

namespace BasicCrm.Host.Mcp;

/// <summary>Deixa o chat criar e ajustar agentes. Rodar continua sendo só pelo botão na tela.</summary>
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
        [Description("Nome curto do botão (ex.: Pesquisar leads).")] string name,
        [Description(PromptDescription)] string prompt,
        [Description("Uma frase sobre o que ele faz.")] string? description = null,
        [Description("Projeto em que o agente trabalha, se houver.")] int? projectId = null,
        CancellationToken cancellationToken = default) =>
        agents.CreateAsync(new SaveAgentRequest(name, description, prompt, projectId), cancellationToken);

    [McpServerTool(Name = "update_agent", Idempotent = true)]
    [Description("Altera um agente existente. Envie todos os campos, como devem ficar.")]
    public static Task<AgentDto> UpdateAgent(
        AgentService agents,
        int agentId,
        string name,
        [Description(PromptDescription)] string prompt,
        string? description = null,
        int? projectId = null,
        CancellationToken cancellationToken = default) =>
        agents.UpdateAsync(agentId, new SaveAgentRequest(name, description, prompt, projectId), cancellationToken);
}
