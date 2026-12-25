using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Agents;

/// <summary>
/// Agentes são tarefas salvas (ex.: "pesquise 5 leads em {{cidade}}") que o usuário dispara por um botão.
/// Aqui ficam as definições e o histórico de execuções; quem roda de fato é o executor do Host.
/// </summary>
public class AgentService(ICrmDbContext db, IClock clock)
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 300;
    public const int PromptMaxLength = 20_000;
    private const int MaxRunsListed = 100;

    public async Task<IReadOnlyList<AgentDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var rows = await db.AgentDefinitions
            .OrderBy(agent => agent.Name)
            .Select(agent => new
            {
                Agent = agent,
                ProjectName = agent.Project == null ? null : agent.Project.Name,
                LastRun = agent.Runs.OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        return rows.Select(row => ToDto(row.Agent, row.ProjectName, row.LastRun is null ? null : ToSummary(row.LastRun, row.Agent.Name))).ToList();
    }

    public async Task<AgentDto> GetAsync(int agentId, CancellationToken cancellationToken = default)
    {
        var agent = await FindAsync(agentId, cancellationToken);
        var lastRun = await db.AgentRuns.Where(run => run.AgentDefinitionId == agentId)
            .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return ToDto(agent, agent.Project?.Name, lastRun is null ? null : ToSummary(lastRun, agent.Name));
    }

    public async Task<AgentDto> CreateAsync(SaveAgentRequest request, CancellationToken cancellationToken = default)
    {
        var agent = new AgentDefinition { Name = "", Prompt = "", CreatedAt = clock.UtcNow };
        await ApplyAsync(agent, request, cancellationToken);
        db.AgentDefinitions.Add(agent);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(agent.Id, cancellationToken);
    }

    public async Task<AgentDto> UpdateAsync(int agentId, SaveAgentRequest request, CancellationToken cancellationToken = default)
    {
        var agent = await FindAsync(agentId, cancellationToken);
        await ApplyAsync(agent, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(agentId, cancellationToken);
    }

    public async Task DeleteAsync(int agentId, CancellationToken cancellationToken = default)
    {
        var agent = await FindAsync(agentId, cancellationToken);
        if (await db.AgentRuns.AnyAsync(run => run.AgentDefinitionId == agentId && run.Status == AgentRunStatus.Running, cancellationToken))
            throw new BusinessRuleException("Este agente está rodando. Pare a execução antes de excluí-lo.");

        db.AgentDefinitions.Remove(agent);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<StartedAgentRun> StartRunAsync(int agentId, IReadOnlyDictionary<string, string>? inputs, CancellationToken cancellationToken = default)
    {
        var agent = await FindAsync(agentId, cancellationToken);
        var prompt = PromptFields.Fill(agent.Prompt, inputs);

        var run = new AgentRun
        {
            AgentDefinitionId = agent.Id,
            Status = AgentRunStatus.Running,
            Prompt = prompt,
            Inputs = (inputs ?? new Dictionary<string, string>()).ToDictionary(pair => pair.Key.Trim(), pair => pair.Value.Trim()),
            StartedAt = clock.UtcNow,
        };
        db.AgentRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        return new StartedAgentRun(run.Id, agent.Name, prompt, agent.ProjectId);
    }

    public async Task FinishRunAsync(int runId, AgentRunStatus status, string? transcript, string? error, CancellationToken cancellationToken = default)
    {
        if (status == AgentRunStatus.Running)
            throw new ArgumentException("Uma execução não pode terminar como Running.", nameof(status));

        var run = await db.AgentRuns.SingleOrDefaultAsync(run => run.Id == runId, cancellationToken)
            ?? throw new NotFoundException("Execução não encontrada.");
        run.Status = status;
        run.Transcript = transcript;
        run.Error = error;
        run.FinishedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Execuções que estavam rodando quando o programa fechou não têm mais processo; ficam marcadas como interrompidas.</summary>
    public async Task<int> MarkUnfinishedRunsAsInterruptedAsync(CancellationToken cancellationToken = default)
    {
        var unfinished = await db.AgentRuns.Where(run => run.Status == AgentRunStatus.Running).ToListAsync(cancellationToken);
        foreach (var run in unfinished)
        {
            run.Status = AgentRunStatus.Interrupted;
            run.FinishedAt = clock.UtcNow;
            run.Error = "O programa foi fechado durante a execução.";
        }
        await db.SaveChangesAsync(cancellationToken);
        return unfinished.Count;
    }

    public async Task<IReadOnlyList<AgentRunSummaryDto>> ListRunsAsync(int? agentId, int limit = 30, CancellationToken cancellationToken = default)
    {
        return await db.AgentRuns
            .Where(run => agentId == null || run.AgentDefinitionId == agentId)
            .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
            .Take(Math.Clamp(limit, 1, MaxRunsListed))
            .Select(run => new AgentRunSummaryDto(
                run.Id, run.AgentDefinitionId, run.AgentDefinition!.Name, run.Status, run.Inputs, run.StartedAt, run.FinishedAt, run.Error))
            .ToListAsync(cancellationToken);
    }

    public async Task<AgentRunDto> GetRunAsync(int runId, CancellationToken cancellationToken = default)
    {
        var run = await db.AgentRuns.Include(run => run.AgentDefinition).SingleOrDefaultAsync(run => run.Id == runId, cancellationToken)
            ?? throw new NotFoundException("Execução não encontrada.");
        return new AgentRunDto(ToSummary(run, run.AgentDefinition!.Name), run.Prompt, run.Transcript);
    }

    private async Task ApplyAsync(AgentDefinition agent, SaveAgentRequest request, CancellationToken cancellationToken)
    {
        var name = RequiredText.Normalize(request.Name, "Nome do agente", NameMaxLength);
        if (await db.AgentDefinitions.AnyAsync(other => other.Id != agent.Id && other.Name.ToLower() == name.ToLower(), cancellationToken))
            throw new BusinessRuleException("Já existe um agente com esse nome.");
        if (request.ProjectId is { } projectId && !await db.Projects.AnyAsync(project => project.Id == projectId, cancellationToken))
            throw new NotFoundException("Projeto não encontrado.");

        agent.Name = name;
        agent.Description = OptionalText.Normalize(request.Description, "Descrição", DescriptionMaxLength);
        agent.Prompt = RequiredText.Normalize(request.Prompt, "Tarefa do agente", PromptMaxLength);
        agent.ProjectId = request.ProjectId;
        agent.UpdatedAt = clock.UtcNow;
    }

    private async Task<AgentDefinition> FindAsync(int agentId, CancellationToken cancellationToken) =>
        await db.AgentDefinitions.Include(agent => agent.Project).SingleOrDefaultAsync(agent => agent.Id == agentId, cancellationToken)
        ?? throw new NotFoundException("Agente não encontrado.");

    private static AgentDto ToDto(AgentDefinition agent, string? projectName, AgentRunSummaryDto? lastRun) =>
        new(agent.Id, agent.Name, agent.Description, agent.Prompt, agent.ProjectId, projectName,
            PromptFields.Extract(agent.Prompt), agent.CreatedAt, agent.UpdatedAt, lastRun);

    private static AgentRunSummaryDto ToSummary(AgentRun run, string agentName) =>
        new(run.Id, run.AgentDefinitionId, agentName, run.Status, run.Inputs, run.StartedAt, run.FinishedAt, run.Error);
}
