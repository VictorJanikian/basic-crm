using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Service.Common;
using BasicCrm.Service.Contacts;
using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.CustomFields;

public sealed class CustomFieldServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private CustomFieldService CreateService() => new(_database.CreateDbContext());

    private async Task<int> CreateProjectAsync() =>
        (await new ProjectService(_database.CreateDbContext(), new FixedClock())
            .CreateAsync(new CreateProjectRequest("Sites Advocacia", "#6366f1"))).Id;

    [Fact]
    public async Task Key_is_generated_from_the_label_without_accents()
    {
        var projectId = await CreateProjectAsync();

        var field = await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Área de atuação", CustomFieldType.Text));

        Assert.Equal("area_de_atuacao", field.Key);
        Assert.Equal(1, field.Order);
    }

    [Fact]
    public async Task Keys_stay_unique_when_labels_collapse_to_the_same_slug()
    {
        var projectId = await CreateProjectAsync();

        await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Valor", CustomFieldType.Number));
        var second = await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Valor (R$)", CustomFieldType.Number));

        Assert.Equal("valor_r", second.Key);
        var third = await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Valor!", CustomFieldType.Number));
        Assert.Equal("valor_2", third.Key);
    }

    [Fact]
    public async Task Labels_must_be_unique_within_the_project()
    {
        var projectId = await CreateProjectAsync();
        await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Área de atuação", CustomFieldType.Text));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("área DE atuação", CustomFieldType.Text)));
    }

    [Fact]
    public async Task Select_fields_require_options_and_drop_blank_and_duplicated_ones()
    {
        var projectId = await CreateProjectAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Área", CustomFieldType.Select, ["  "])));

        var field = await CreateService().CreateAsync(projectId,
            new CreateCustomFieldRequest("Área", CustomFieldType.Select, ["Família", " família ", "", "Trabalhista"]));
        Assert.Equal(["Família", "Trabalhista"], field.Options);
    }

    [Fact]
    public async Task Deleting_a_field_removes_its_values_from_contacts()
    {
        var projectId = await CreateProjectAsync();
        var field = await CreateService().CreateAsync(projectId, new CreateCustomFieldRequest("Tem site?", CustomFieldType.Bool));
        var contact = await new ContactService(_database.CreateDbContext(), new FixedClock()).CreateAsync(projectId,
            new CreateContactRequest("Dra. Ana", CustomFields: new Dictionary<string, JsonElement> { [field.Key] = JsonSerializer.SerializeToElement(true) }));
        Assert.True(contact.CustomFields.ContainsKey(field.Key));

        await CreateService().DeleteAsync(projectId, field.Id);

        var reloaded = await new ContactService(_database.CreateDbContext(), new FixedClock()).GetAsync(projectId, contact.Id);
        Assert.Empty(reloaded.CustomFields);
    }
}
