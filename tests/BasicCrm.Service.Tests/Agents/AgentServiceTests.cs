using BasicCrm.Entities;
using BasicCrm.Service.Agents;
using BasicCrm.Service.Common;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.Agents;

public sealed class AgentServiceTests : IDisposable
{
    private const string LeadPrompt = "Pesquise {{quantidade}} leads em {{ cidade }} e cadastre. Use a origem Pesquisa: {{Cidade}}.";

    private readonly TestDatabase _database = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private AgentService CreateService() => new(_database.CreateDbContext(), _clock);

    private async Task<int> CreateProjectAsync(string name = "Lila") =>
        (await new ProjectService(_database.CreateDbContext(), _clock).CreateAsync(new CreateProjectRequest(name, "#6366f1"))).Id;

    [Fact]
    public void Fields_are_listed_once_in_order_ignoring_case_and_spaces()
    {
        Assert.Equal(["quantidade", "cidade"], PromptFields.Extract(LeadPrompt));
    }

    [Fact]
    public void Filling_replaces_every_occurrence_of_a_field()
    {
        var prompt = PromptFields.Fill(LeadPrompt, new Dictionary<string, string> { ["Quantidade"] = " 5 ", ["cidade"] = "Campinas" });

        Assert.Equal("Pesquise 5 leads em Campinas e cadastre. Use a origem Pesquisa: Campinas.", prompt);
    }

    [Fact]
    public void Filling_requires_every_field()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            PromptFields.Fill(LeadPrompt, new Dictionary<string, string> { ["quantidade"] = "5", ["cidade"] = "  " }));

        Assert.Contains("cidade", error.Message);
    }

    [Fact]
    public async Task Agent_is_created_with_its_project_and_fields()
    {
        var projectId = await CreateProjectAsync();

        var agent = await CreateService().CreateAsync(new SaveAgentRequest(" Buscar leads ", "  ", LeadPrompt, projectId));

        Assert.Equal("Buscar leads", agent.Name);
        Assert.Null(agent.Description);
        Assert.Equal("Lila", agent.ProjectName);
        Assert.Equal(["quantidade", "cidade"], agent.Fields);
        Assert.Null(agent.LastRun);
    }

    [Fact]
    public async Task Agent_names_are_unique_and_projects_must_exist()
    {
        await CreateService().CreateAsync(new SaveAgentRequest("Buscar leads", null, LeadPrompt, null));

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(new SaveAgentRequest("buscar LEADS", null, "x", null)));
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().CreateAsync(new SaveAgentRequest("Outro", null, "x", 999)));
    }

    [Fact]
    public async Task Starting_a_run_fills_the_prompt_and_records_it_as_running()
    {
        var projectId = await CreateProjectAsync();
        var agent = await CreateService().CreateAsync(new SaveAgentRequest("Buscar leads", null, LeadPrompt, projectId));

        var started = await CreateService().StartRunAsync(agent.Id, new Dictionary<string, string> { ["quantidade"] = "3", ["cidade"] = "Santos" });

        Assert.Equal(projectId, started.ProjectId);
        Assert.Equal("Pesquise 3 leads em Santos e cadastre. Use a origem Pesquisa: Santos.", started.Prompt);
        var run = await CreateService().GetRunAsync(started.RunId);
        Assert.Equal(AgentRunStatus.Running, run.Run.Status);
        Assert.Equal("Santos", run.Run.Inputs["cidade"]);
        Assert.Equal(started.RunId, (await CreateService().GetAsync(agent.Id)).LastRun?.Id);
    }

    [Fact]
    public async Task Finishing_a_run_stores_the_outcome()
    {
        var agent = await CreateService().CreateAsync(new SaveAgentRequest("Resumo", null, "Resuma o funil.", null));
        var started = await CreateService().StartRunAsync(agent.Id, null);

        await CreateService().FinishRunAsync(started.RunId, AgentRunStatus.Succeeded, "[]", null);

        var run = await CreateService().GetRunAsync(started.RunId);
        Assert.Equal(AgentRunStatus.Succeeded, run.Run.Status);
        Assert.Equal("[]", run.Transcript);
        Assert.NotNull(run.Run.FinishedAt);
        Assert.Equal(AgentRunStatus.Succeeded, (await CreateService().ListAsync()).Single().LastRun?.Status);
    }

    [Fact]
    public async Task Runs_left_running_when_the_program_closed_become_interrupted()
    {
        var agent = await CreateService().CreateAsync(new SaveAgentRequest("Resumo", null, "Resuma o funil.", null));
        var started = await CreateService().StartRunAsync(agent.Id, null);

        Assert.Equal(1, await CreateService().MarkUnfinishedRunsAsInterruptedAsync());

        Assert.Equal(AgentRunStatus.Interrupted, (await CreateService().GetRunAsync(started.RunId)).Run.Status);
    }

    [Fact]
    public async Task A_running_agent_cannot_be_deleted_but_a_finished_one_takes_its_history_along()
    {
        var agent = await CreateService().CreateAsync(new SaveAgentRequest("Resumo", null, "Resuma o funil.", null));
        var started = await CreateService().StartRunAsync(agent.Id, null);

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(agent.Id));

        await CreateService().FinishRunAsync(started.RunId, AgentRunStatus.Cancelled, null, null);
        await CreateService().DeleteAsync(agent.Id);
        Assert.Empty(await CreateService().ListRunsAsync(null));
    }

    [Fact]
    public async Task Deleting_the_project_keeps_the_agent_without_a_project()
    {
        var projectId = await CreateProjectAsync();
        var agent = await CreateService().CreateAsync(new SaveAgentRequest("Buscar leads", null, LeadPrompt, projectId));

        await new ProjectService(_database.CreateDbContext(), _clock).DeleteAsync(projectId);

        var reloaded = await CreateService().GetAsync(agent.Id);
        Assert.Null(reloaded.ProjectId);
    }
}
