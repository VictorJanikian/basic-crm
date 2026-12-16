using BasicCrm.Service.Common;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.Projects;

public sealed class ProjectServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private ProjectService CreateService() => new(_database.CreateDbContext(), _clock);

    [Fact]
    public async Task New_project_gets_the_default_pipeline_with_an_exit_stage()
    {
        var project = await CreateService().CreateAsync(new CreateProjectRequest("Lila", "#6366F1"));

        Assert.Equal("#6366f1", project.Color);
        Assert.Equal(["Prospectar", "Prospectado", "Follow-up", "Fechado", "Perdido"], project.Stages.Select(s => s.Name));
        Assert.Equal([1, 2, 3, 4, 5], project.Stages.Select(s => s.Order));
        Assert.True(project.Stages.Single(s => s.Name == "Perdido").IsExit);
        Assert.All(project.Stages.Where(s => s.Name != "Perdido"), s => Assert.False(s.IsExit));
    }

    [Theory]
    [InlineData("Lila")]
    [InlineData("  lila ")]
    [InlineData("LILA")]
    public async Task Project_names_must_be_unique_ignoring_case_and_spaces(string duplicatedName)
    {
        await CreateService().CreateAsync(new CreateProjectRequest("Lila", "#6366f1"));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(new CreateProjectRequest(duplicatedName, "#6366f1")));
    }

    [Fact]
    public async Task Project_names_with_accents_are_compared_ignoring_case()
    {
        await CreateService().CreateAsync(new CreateProjectRequest("Área Jurídica", "#6366f1"));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(new CreateProjectRequest("área jurídica", "#6366f1")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Project_name_is_required(string name)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(new CreateProjectRequest(name, "#6366f1")));
    }

    [Theory]
    [InlineData("blue")]
    [InlineData("#fff")]
    [InlineData("6366f1")]
    public async Task Project_color_must_be_a_hex_color(string color)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(new CreateProjectRequest("Lila", color)));
    }

    [Fact]
    public async Task Archived_projects_are_hidden_unless_requested()
    {
        var lila = await CreateService().CreateAsync(new CreateProjectRequest("Lila", "#6366f1"));
        await CreateService().CreateAsync(new CreateProjectRequest("Sites Advocacia", "#10b981"));

        await CreateService().ArchiveAsync(lila.Id);

        var active = await CreateService().ListAsync(includeArchived: false);
        var all = await CreateService().ListAsync(includeArchived: true);
        Assert.Equal(["Sites Advocacia"], active.Select(p => p.Name));
        Assert.Equal(2, all.Count);
        Assert.True(all.Single(p => p.Id == lila.Id).IsArchived);

        await CreateService().UnarchiveAsync(lila.Id);
        Assert.Equal(2, (await CreateService().ListAsync(includeArchived: false)).Count);
    }

    [Fact]
    public async Task Updating_keeps_the_project_and_renames_it()
    {
        var project = await CreateService().CreateAsync(new CreateProjectRequest("Lila", "#6366f1"));

        var updated = await CreateService().UpdateAsync(project.Id, new UpdateProjectRequest("Lila Saúde", "#ec4899"));

        Assert.Equal("Lila Saúde", updated.Name);
        Assert.Equal("#ec4899", updated.Color);
        Assert.Equal(5, updated.Stages.Count);
    }

    [Fact]
    public async Task Deleting_removes_the_project()
    {
        var project = await CreateService().CreateAsync(new CreateProjectRequest("Lila", "#6366f1"));

        await CreateService().DeleteAsync(project.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetAsync(project.Id));
    }
}
