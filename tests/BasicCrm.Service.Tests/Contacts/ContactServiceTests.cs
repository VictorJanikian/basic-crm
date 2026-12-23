using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Service.Common;
using BasicCrm.Service.Contacts;
using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Interactions;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Stages;
using BasicCrm.Service.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.Contacts;

public sealed class ContactServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private ContactService CreateService() => new(_database.CreateDbContext(), _clock);

    private async Task<ProjectDetailDto> CreateProjectAsync(string name = "Lila") =>
        await new ProjectService(_database.CreateDbContext(), _clock).CreateAsync(new CreateProjectRequest(name, "#ec4899"));

    private static int StageId(ProjectDetailDto project, string stageName) => project.Stages.Single(s => s.Name == stageName).Id;

    private static Dictionary<string, JsonElement> Fields(params (string Key, object? Value)[] values) =>
        values.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value));

    [Fact]
    public async Task Moving_with_an_interaction_links_it_to_the_transition()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana"));
        var interaction = new CreateInteractionRequest(InteractionChannel.WhatsApp, Messages: [new(MessageSender.Me, null, "Oi")]);

        var moved = await CreateService().MoveToStageAsync(
            project.Id, contact.Id, new MoveContactStageRequest(StageId(project, "Prospectado"), interaction));

        Assert.Equal(1, moved.InteractionCount);
        Assert.Equal(1, Assert.Single(await CreateService().ListAsync(project.Id)).InteractionCount);
        await using var db = _database.CreateDbContext();
        var transition = await db.StageTransitions.Include(t => t.Interaction).OrderBy(t => t.Id).LastAsync();
        Assert.Equal("Prospectado", transition.ToStageName);
        Assert.Equal(contact.Id, transition.Interaction!.ContactId);
    }

    [Fact]
    public async Task An_invalid_interaction_does_not_move_the_contact()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana"));
        var unassigned = new CreateInteractionRequest(InteractionChannel.Instagram, Messages: [new(null, null, "Oi")]);

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().MoveToStageAsync(
            project.Id, contact.Id, new MoveContactStageRequest(StageId(project, "Prospectado"), unassigned)));

        var unchanged = await CreateService().GetAsync(project.Id, contact.Id);
        Assert.Equal(contact.StageId, unchanged.StageId);
        Assert.Equal(0, unchanged.InteractionCount);
    }

    [Fact]
    public async Task Contacts_are_listed_from_the_most_recently_added()
    {
        var project = await CreateProjectAsync();
        await CreateService().CreateAsync(project.Id, new CreateContactRequest("Bruna"));
        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana"));
        await CreateService().CreateAsync(project.Id, new CreateContactRequest("Carla"));

        var contacts = await CreateService().ListAsync(project.Id);

        Assert.Equal(["Carla", "Ana", "Bruna"], contacts.Select(c => c.Name));
    }

    [Fact]
    public async Task New_contact_starts_in_the_first_normal_stage_and_records_the_entry()
    {
        var project = await CreateProjectAsync();

        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Tha Vida"));

        Assert.Equal(StageId(project, "Prospectar"), contact.StageId);
        Assert.Equal(_clock.UtcNow, contact.StageChangedAt);
        await using var db = _database.CreateDbContext();
        var transition = await db.StageTransitions.SingleAsync();
        Assert.Null(transition.FromStageId);
        Assert.Equal("Prospectar", transition.ToStageName);
    }

    [Fact]
    public async Task Contact_can_be_created_directly_in_a_given_stage()
    {
        var project = await CreateProjectAsync();

        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", StageId: StageId(project, "Follow-up")));

        Assert.Equal(StageId(project, "Follow-up"), contact.StageId);
    }

    [Fact]
    public async Task Stage_from_another_project_is_rejected()
    {
        var lila = await CreateProjectAsync();
        var other = await CreateProjectAsync("Sites Advocacia");

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(lila.Id, new CreateContactRequest("Fulano", StageId: other.Stages[0].Id)));
    }

    [Fact]
    public async Task Text_fields_are_trimmed_and_blank_ones_become_null()
    {
        var project = await CreateProjectAsync();

        var contact = await CreateService().CreateAsync(project.Id,
            new CreateContactRequest("  Tha Vida ", Company: "   ", Email: " Tha@Exemplo.com ", Instagram: "@thavida"));

        Assert.Equal("Tha Vida", contact.Name);
        Assert.Null(contact.Company);
        Assert.Equal("tha@exemplo.com", contact.Email);
        Assert.Equal("thavida", contact.Instagram);
    }

    [Theory]
    [InlineData("https://www.instagram.com/thavida/", "thavida")]
    [InlineData("instagram.com/thavida?igsh=abc", "thavida")]
    [InlineData("thavida", "thavida")]
    public async Task Instagram_accepts_profile_links(string input, string expected)
    {
        var project = await CreateProjectAsync();

        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", Instagram: input));

        Assert.Equal(expected, contact.Instagram);
    }

    [Theory]
    [InlineData("sem-arroba")]
    [InlineData("a@b")]
    [InlineData("Fulano <a@b.com>")]
    public async Task Invalid_emails_are_rejected(string email)
    {
        var project = await CreateProjectAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", Email: email)));
    }

    [Fact]
    public async Task Custom_fields_are_validated_and_normalized()
    {
        var project = await CreateProjectAsync();
        var fields = new CustomFieldService(_database.CreateDbContext());
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Área", CustomFieldType.Select, ["Família", "Trabalhista"]));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Valor", CustomFieldType.Number));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Reunião", CustomFieldType.Date));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Tem site?", CustomFieldType.Bool));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Site", CustomFieldType.Url));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Indicação", CustomFieldType.Text));

        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Dra. Ana", CustomFields: Fields(
            ("area", "família"),
            ("valor", "2.500,50".Replace(".", "")),
            ("reuniao", "2026-12-20"),
            ("tem_site", false),
            ("site", "ana.adv.br"),
            ("indicacao", "   "))));

        Assert.Equal("Família", contact.CustomFields["area"].GetString());
        Assert.Equal(2500.50m, contact.CustomFields["valor"].GetDecimal());
        Assert.Equal("2026-12-20", contact.CustomFields["reuniao"].GetString());
        Assert.False(contact.CustomFields["tem_site"].GetBoolean());
        Assert.Equal("https://ana.adv.br/", contact.CustomFields["site"].GetString());
        Assert.False(contact.CustomFields.ContainsKey("indicacao"));
    }

    [Theory]
    [InlineData("area", "Cível")]
    [InlineData("valor", "muito")]
    [InlineData("reuniao", "20/12/2026")]
    [InlineData("tem_site", "sim")]
    [InlineData("inexistente", "x")]
    public async Task Invalid_custom_field_values_are_rejected(string key, string value)
    {
        var project = await CreateProjectAsync();
        var fields = new CustomFieldService(_database.CreateDbContext());
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Área", CustomFieldType.Select, ["Família"]));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Valor", CustomFieldType.Number));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Reunião", CustomFieldType.Date));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Tem site?", CustomFieldType.Bool));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", CustomFields: Fields((key, value)))));
    }

    [Fact]
    public async Task Required_custom_fields_must_be_filled()
    {
        var project = await CreateProjectAsync();
        await new CustomFieldService(_database.CreateDbContext())
            .CreateAsync(project.Id, new CreateCustomFieldRequest("Cidade", CustomFieldType.Text, Required: true));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano")));
        Assert.Contains("Cidade", error.Message);
    }

    [Fact]
    public async Task Advance_follows_the_normal_stages_and_stops_at_the_last_one()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano"));

        var visited = new List<int>();
        for (var step = 0; step < 3; step++)
        {
            _clock.UtcNow = _clock.UtcNow.AddHours(1);
            contact = await CreateService().AdvanceAsync(project.Id, contact.Id);
            visited.Add(contact.StageId);
        }

        Assert.Equal([StageId(project, "Prospectado"), StageId(project, "Follow-up"), StageId(project, "Fechado")], visited);
        Assert.Equal(_clock.UtcNow, contact.StageChangedAt);
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AdvanceAsync(project.Id, contact.Id));
    }

    [Fact]
    public async Task Advance_skips_exit_stages_placed_between_normal_ones_in_the_order()
    {
        var project = await CreateProjectAsync();
        await new StageService(_database.CreateDbContext())
            .CreateAsync(project.Id, new CreateStageRequest("Sem interesse", "#64748b", IsExit: true));
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", StageId: StageId(project, "Follow-up")));

        contact = await CreateService().AdvanceAsync(project.Id, contact.Id);

        Assert.Equal(StageId(project, "Fechado"), contact.StageId);
    }

    [Fact]
    public async Task Contact_in_an_exit_stage_cannot_advance_but_can_return_to_the_pipeline()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano"));

        contact = await CreateService().MoveToStageAsync(project.Id, contact.Id, new MoveContactStageRequest(StageId(project, "Perdido")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AdvanceAsync(project.Id, contact.Id));

        contact = await CreateService().MoveToStageAsync(project.Id, contact.Id, new MoveContactStageRequest(StageId(project, "Follow-up")));
        Assert.Equal(StageId(project, "Follow-up"), contact.StageId);

        await using var db = _database.CreateDbContext();
        var history = await db.StageTransitions.OrderBy(t => t.Id).Select(t => $"{t.FromStageName}>{t.ToStageName}").ToListAsync();
        Assert.Equal([">Prospectar", "Prospectar>Perdido", "Perdido>Follow-up"], history);
    }

    [Fact]
    public async Task Moving_to_the_current_stage_does_not_record_a_transition()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano"));

        await CreateService().MoveToStageAsync(project.Id, contact.Id, new MoveContactStageRequest(contact.StageId));

        await using var db = _database.CreateDbContext();
        Assert.Equal(1, await db.StageTransitions.CountAsync());
    }

    [Fact]
    public async Task Contact_from_another_project_is_not_found()
    {
        var lila = await CreateProjectAsync();
        var other = await CreateProjectAsync("Sites Advocacia");
        var contact = await CreateService().CreateAsync(lila.Id, new CreateContactRequest("Fulano"));

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetAsync(other.Id, contact.Id));
    }

    [Fact]
    public async Task Update_changes_data_but_keeps_the_stage()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Fulano", StageId: StageId(project, "Follow-up")));
        _clock.UtcNow = _clock.UtcNow.AddDays(1);

        var updated = await CreateService().UpdateAsync(project.Id, contact.Id, new ContactInput("Fulano de Tal", Company: "Escritório X"));

        Assert.Equal("Fulano de Tal", updated.Name);
        Assert.Equal("Escritório X", updated.Company);
        Assert.Equal(contact.StageId, updated.StageId);
        Assert.Equal(_clock.UtcNow, updated.UpdatedAt);
        Assert.Equal(contact.StageChangedAt, updated.StageChangedAt);
    }

    [Fact]
    public async Task Patching_changes_only_the_informed_fields()
    {
        var project = await CreateProjectAsync();
        var fields = new CustomFieldService(_database.CreateDbContext());
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Área", CustomFieldType.Select, ["Família", "Trabalhista"]));
        await fields.CreateAsync(project.Id, new CreateCustomFieldRequest("Valor", CustomFieldType.Number));
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest(
            "Ana", Company: "Clínica", Phone: "11 99999-0000", CustomFields: Fields(("area", "Família"), ("valor", 1500))));

        var patched = await CreateService().PatchAsync(project.Id, contact.Id, new ContactPatch(
            Company: "", Email: "ANA@lila.com", CustomFields: Fields(("valor", null), ("area", "trabalhista"))));

        Assert.Equal("Ana", patched.Name);
        Assert.Null(patched.Company);
        Assert.Equal("11 99999-0000", patched.Phone);
        Assert.Equal("ana@lila.com", patched.Email);
        Assert.Equal(["area"], patched.CustomFields.Keys);
        Assert.Equal("Trabalhista", patched.CustomFields["area"].GetString());
    }

    [Fact]
    public async Task Patching_validates_like_a_full_update()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana"));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().PatchAsync(project.Id, contact.Id, new ContactPatch(Name: " ")));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().PatchAsync(project.Id, contact.Id, new ContactPatch(CustomFields: Fields(("inexistente", "x")))));
    }

    [Fact]
    public async Task A_contact_can_be_found_by_id_alone()
    {
        var project = await CreateProjectAsync();
        var contact = await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana"));

        var found = await CreateService().FindByIdAsync(contact.Id);

        Assert.Equal(project.Id, found.ProjectId);
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().FindByIdAsync(contact.Id + 1));
    }

    [Fact]
    public async Task Search_ignores_case_and_accents_across_projects()
    {
        var lila = await CreateProjectAsync("Lila");
        var sites = await CreateProjectAsync("Sites Advocacia");
        await CreateService().CreateAsync(lila.Id, new CreateContactRequest("João Pereira", Company: "Clínica Sorriso"));
        await CreateService().CreateAsync(sites.Id, new CreateContactRequest("Joana", Company: "Pereira Advogados"));
        await CreateService().CreateAsync(sites.Id, new CreateContactRequest("Carla"));

        var results = await CreateService().SearchAsync(new ContactSearchRequest("joao CLINICA"));

        var result = Assert.Single(results);
        Assert.Equal("João Pereira", result.Contact.Name);
        Assert.Equal("Lila", result.ProjectName);
        Assert.Equal("Prospectar", result.StageName);
        Assert.Equal(["Joana", "João Pereira"], (await CreateService().SearchAsync(new ContactSearchRequest("pereira"))).Select(r => r.Contact.Name));
    }

    [Fact]
    public async Task Search_matches_phones_by_digits()
    {
        var project = await CreateProjectAsync();
        await CreateService().CreateAsync(project.Id, new CreateContactRequest("Ana", Phone: "+55 (11) 99999-0000"));

        Assert.Single(await CreateService().SearchAsync(new ContactSearchRequest("11999990000")));
        Assert.Single(await CreateService().SearchAsync(new ContactSearchRequest("99999-0000")));
        Assert.Empty(await CreateService().SearchAsync(new ContactSearchRequest("11888880000")));
    }

    [Fact]
    public async Task Search_filters_by_project_and_stage_and_respects_the_limit()
    {
        var lila = await CreateProjectAsync("Lila");
        var sites = await CreateProjectAsync("Sites Advocacia");
        var ana = await CreateService().CreateAsync(lila.Id, new CreateContactRequest("Ana"));
        await CreateService().CreateAsync(lila.Id, new CreateContactRequest("Bruna"));
        await CreateService().CreateAsync(sites.Id, new CreateContactRequest("Carla"));
        await CreateService().MoveToStageAsync(lila.Id, ana.Id, new MoveContactStageRequest(StageId(lila, "Prospectado")));

        Assert.Equal(2, (await CreateService().SearchAsync(new ContactSearchRequest(ProjectId: lila.Id))).Count);
        Assert.Equal("Ana", Assert.Single(await CreateService().SearchAsync(
            new ContactSearchRequest(ProjectId: lila.Id, StageId: StageId(lila, "Prospectado")))).Contact.Name);
        Assert.Single(await CreateService().SearchAsync(new ContactSearchRequest(Limit: 1)));
    }
}
