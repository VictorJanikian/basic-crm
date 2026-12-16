using BasicCrm.Entities;
using BasicCrm.Service.Common;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Stages;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.Stages;

public sealed class StageServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private StageService CreateService() => new(_database.CreateDbContext());

    private async Task<ProjectDetailDto> CreateProjectAsync() =>
        await new ProjectService(_database.CreateDbContext(), new FixedClock())
            .CreateAsync(new CreateProjectRequest("Lila", "#6366f1"));

    private async Task<IReadOnlyList<string>> StageNamesAsync(int projectId) =>
        (await CreateService().ListAsync(projectId)).Select(s => s.Name).ToList();

    [Fact]
    public async Task New_normal_stage_is_placed_before_the_exit_stages()
    {
        var project = await CreateProjectAsync();

        await CreateService().CreateAsync(project.Id, new CreateStageRequest("Reunião", "#8b5cf6"));

        Assert.Equal(["Prospectar", "Prospectado", "Follow-up", "Fechado", "Reunião", "Perdido"], await StageNamesAsync(project.Id));
    }

    [Fact]
    public async Task New_exit_stage_is_placed_at_the_end()
    {
        var project = await CreateProjectAsync();

        await CreateService().CreateAsync(project.Id, new CreateStageRequest("Sem interesse", "#64748b", IsExit: true));

        var stages = await CreateService().ListAsync(project.Id);
        Assert.Equal("Sem interesse", stages[^1].Name);
        Assert.Equal(Enumerable.Range(1, 6), stages.Select(s => s.Order));
    }

    [Fact]
    public async Task Stage_names_must_be_unique_within_the_project()
    {
        var project = await CreateProjectAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(project.Id, new CreateStageRequest("follow-up", "#8b5cf6")));
    }

    [Fact]
    public async Task Reorder_always_keeps_exit_stages_after_normal_stages()
    {
        var project = await CreateProjectAsync();
        var ids = project.Stages.ToDictionary(s => s.Name, s => s.Id);

        await CreateService().ReorderAsync(project.Id, new ReorderStagesRequest(
        [
            ids["Perdido"], ids["Fechado"], ids["Prospectar"], ids["Prospectado"], ids["Follow-up"],
        ]));

        Assert.Equal(["Fechado", "Prospectar", "Prospectado", "Follow-up", "Perdido"], await StageNamesAsync(project.Id));
    }

    [Fact]
    public async Task Reorder_requires_every_stage_exactly_once()
    {
        var project = await CreateProjectAsync();
        var ids = project.Stages.Select(s => s.Id).ToList();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().ReorderAsync(project.Id, new ReorderStagesRequest(ids.Skip(1).ToList())));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().ReorderAsync(project.Id, new ReorderStagesRequest([.. ids, ids[0]])));
    }

    [Fact]
    public async Task Turning_a_stage_into_exit_moves_it_to_the_exit_group()
    {
        var project = await CreateProjectAsync();
        var prospectado = project.Stages.Single(s => s.Name == "Prospectado");

        await CreateService().UpdateAsync(project.Id, prospectado.Id,
            new UpdateStageRequest("Descartado", prospectado.Color, PromptInteraction: false, IsExit: true));

        var stages = await CreateService().ListAsync(project.Id);
        Assert.Equal(["Prospectar", "Follow-up", "Fechado", "Perdido", "Descartado"], stages.Select(s => s.Name));
        Assert.Equal(Enumerable.Range(1, 5), stages.Select(s => s.Order));
    }

    [Fact]
    public async Task Turning_an_exit_into_a_normal_stage_moves_it_before_the_exits()
    {
        var project = await CreateProjectAsync();
        await CreateService().CreateAsync(project.Id, new CreateStageRequest("Sem interesse", "#64748b", IsExit: true));
        var perdido = project.Stages.Single(s => s.Name == "Perdido");

        await CreateService().UpdateAsync(project.Id, perdido.Id,
            new UpdateStageRequest("Perdido", perdido.Color, PromptInteraction: true, IsExit: false));

        Assert.Equal(["Prospectar", "Prospectado", "Follow-up", "Fechado", "Perdido", "Sem interesse"], await StageNamesAsync(project.Id));
    }

    [Fact]
    public async Task The_pipeline_keeps_at_least_one_normal_stage()
    {
        var project = await CreateProjectAsync();
        var normalStages = project.Stages.Where(s => !s.IsExit).ToList();
        foreach (var stage in normalStages.Skip(1))
            await CreateService().DeleteAsync(project.Id, stage.Id);

        var lastNormal = normalStages[0];
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().DeleteAsync(project.Id, lastNormal.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().UpdateAsync(project.Id, lastNormal.Id,
                new UpdateStageRequest(lastNormal.Name, lastNormal.Color, false, IsExit: true)));
    }

    [Fact]
    public async Task Stage_with_contacts_cannot_be_removed()
    {
        var project = await CreateProjectAsync();
        var stage = project.Stages[0];
        await using (var dbContext = _database.CreateDbContext())
        {
            dbContext.Contacts.Add(new Contact { Name = "Fulano", ProjectId = project.Id, StageId = stage.Id });
            await dbContext.SaveChangesAsync();
        }

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().DeleteAsync(project.Id, stage.Id));
        Assert.Contains("1 contato", error.Message);
    }

    [Fact]
    public async Task Removing_a_stage_renumbers_the_remaining_ones()
    {
        var project = await CreateProjectAsync();

        await CreateService().DeleteAsync(project.Id, project.Stages.Single(s => s.Name == "Prospectado").Id);

        var stages = await CreateService().ListAsync(project.Id);
        Assert.Equal(Enumerable.Range(1, 4), stages.Select(s => s.Order));
    }

    [Fact]
    public async Task Stage_from_another_project_is_not_found()
    {
        var lila = await CreateProjectAsync();
        var other = await new ProjectService(_database.CreateDbContext(), new FixedClock())
            .CreateAsync(new CreateProjectRequest("Sites Advocacia", "#10b981"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService().DeleteAsync(lila.Id, other.Stages[0].Id));
    }
}
