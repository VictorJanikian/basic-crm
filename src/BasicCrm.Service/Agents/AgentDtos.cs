using BasicCrm.Entities;

namespace BasicCrm.Service.Agents;

public record SaveAgentRequest(string Name, string? Description, string Prompt, int? ProjectId);

public record AgentDto(
    int Id,
    string Name,
    string? Description,
    string Prompt,
    int? ProjectId,
    string? ProjectName,
    IReadOnlyList<string> Fields,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    AgentRunSummaryDto? LastRun);

public record AgentRunSummaryDto(
    int Id,
    int AgentId,
    string AgentName,
    AgentRunStatus Status,
    IReadOnlyDictionary<string, string> Inputs,
    DateTime StartedAt,
    DateTime? FinishedAt,
    string? Error);

public record AgentRunDto(AgentRunSummaryDto Run, string Prompt, string? Transcript);

public record StartAgentRunRequest(Dictionary<string, string>? Inputs);

/// <summary>O que o executor precisa para rodar: a tarefa já com os campos preenchidos e o projeto de contexto.</summary>
public record StartedAgentRun(int RunId, string AgentName, string Prompt, int? ProjectId);
