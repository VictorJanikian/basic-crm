using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Stages;

public class StageService(ICrmDbContext db)
{
    public const int NameMaxLength = 80;

    public async Task<IReadOnlyList<StageDto>> ListAsync(int projectId, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        return await ListStagesAsync(projectId, cancellationToken);
    }

    public async Task<StageDto> CreateAsync(int projectId, CreateStageRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var stages = await LoadOrderedStagesAsync(projectId, cancellationToken);
        var name = RequiredText.Normalize(request.Name, "Nome da etapa", NameMaxLength);
        EnsureUniqueName(stages, name, ignoredStageId: null);

        var stage = new PipelineStage
        {
            ProjectId = projectId,
            Name = name,
            Color = HexColor.Normalize(request.Color),
            PromptInteraction = request.PromptInteraction,
            IsExit = request.IsExit,
        };

        InsertKeepingGroups(stages, stage);
        Renumber(stages);
        db.PipelineStages.Add(stage);
        await db.SaveChangesAsync(cancellationToken);

        return StageDto.From(stage, contactCount: 0);
    }

    public async Task<StageDto> UpdateAsync(int projectId, int stageId, UpdateStageRequest request, CancellationToken cancellationToken = default)
    {
        var stages = await LoadOrderedStagesAsync(projectId, cancellationToken);
        var stage = stages.SingleOrDefault(s => s.Id == stageId)
            ?? throw new NotFoundException("Etapa não encontrada.");

        var name = RequiredText.Normalize(request.Name, "Nome da etapa", NameMaxLength);
        EnsureUniqueName(stages, name, ignoredStageId: stageId);

        if (request.IsExit && !stage.IsExit && stages.Count(s => !s.IsExit) == 1)
            throw new BusinessRuleException("O funil precisa ter pelo menos uma etapa normal.");

        var groupChanged = stage.IsExit != request.IsExit;
        stage.Name = name;
        stage.Color = HexColor.Normalize(request.Color);
        stage.PromptInteraction = request.PromptInteraction;
        stage.IsExit = request.IsExit;

        if (groupChanged)
        {
            stages.Remove(stage);
            InsertKeepingGroups(stages, stage);
            Renumber(stages);
        }

        await db.SaveChangesAsync(cancellationToken);
        return StageDto.From(stage, await CountContactsAsync(stageId, cancellationToken));
    }

    public async Task DeleteAsync(int projectId, int stageId, CancellationToken cancellationToken = default)
    {
        var stages = await LoadOrderedStagesAsync(projectId, cancellationToken);
        var stage = stages.SingleOrDefault(s => s.Id == stageId)
            ?? throw new NotFoundException("Etapa não encontrada.");

        var contactCount = await CountContactsAsync(stageId, cancellationToken);
        if (contactCount > 0)
            throw new BusinessRuleException(
                $"A etapa \"{stage.Name}\" tem {contactCount} contato(s). Mova-os para outra etapa antes de removê-la.");

        if (!stage.IsExit && stages.Count(s => !s.IsExit) == 1)
            throw new BusinessRuleException("O funil precisa ter pelo menos uma etapa normal.");

        stages.Remove(stage);
        Renumber(stages);
        db.PipelineStages.Remove(stage);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Recebe a nova ordem completa. Etapas de saída sempre ficam depois das normais,
    /// independentemente da posição enviada, para o "avançar" nunca cair numa saída.
    /// </summary>
    public async Task<IReadOnlyList<StageDto>> ReorderAsync(int projectId, ReorderStagesRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var stages = await LoadOrderedStagesAsync(projectId, cancellationToken);

        var requestedIds = request.StageIds.ToList();
        var sameStages = requestedIds.Count == stages.Count
            && requestedIds.Distinct().Count() == requestedIds.Count
            && stages.All(s => requestedIds.Contains(s.Id));
        if (!sameStages)
            throw new BusinessRuleException("A nova ordem precisa conter todas as etapas do projeto, uma única vez.");

        var reordered = requestedIds
            .Select(id => stages.Single(s => s.Id == id))
            .OrderBy(s => s.IsExit)
            .ToList();
        Renumber(reordered);

        await db.SaveChangesAsync(cancellationToken);
        return await ListStagesAsync(projectId, cancellationToken);
    }

    private async Task<IReadOnlyList<StageDto>> ListStagesAsync(int projectId, CancellationToken cancellationToken)
    {
        return await db.PipelineStages
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.Order)
            .Select(s => new StageDto(
                s.Id, s.Name, s.Order, s.Color, s.PromptInteraction, s.IsExit,
                db.Contacts.Count(c => c.StageId == s.Id)))
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureProjectExistsAsync(int projectId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
            throw new NotFoundException("Projeto não encontrado.");
    }

    private Task<List<PipelineStage>> LoadOrderedStagesAsync(int projectId, CancellationToken cancellationToken) =>
        db.PipelineStages
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.Order)
            .ToListAsync(cancellationToken);

    private Task<int> CountContactsAsync(int stageId, CancellationToken cancellationToken) =>
        db.Contacts.CountAsync(c => c.StageId == stageId, cancellationToken);

    private static void EnsureUniqueName(IEnumerable<PipelineStage> stages, string name, int? ignoredStageId)
    {
        if (stages.Any(s => s.Id != ignoredStageId && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException($"Já existe uma etapa chamada \"{name}\" neste projeto.");
    }

    private static void InsertKeepingGroups(List<PipelineStage> orderedStages, PipelineStage stage)
    {
        var insertAt = stage.IsExit
            ? orderedStages.Count
            : orderedStages.FindIndex(s => s.IsExit) is var firstExit and >= 0 ? firstExit : orderedStages.Count;
        orderedStages.Insert(insertAt, stage);
    }

    private static void Renumber(List<PipelineStage> orderedStages)
    {
        for (var index = 0; index < orderedStages.Count; index++)
            orderedStages[index].Order = index + 1;
    }
}
