using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing;
using BasicCrm.Service.Common;
using BasicCrm.Service.Contacts;
using BasicCrm.Service.Interactions;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Settings;
using BasicCrm.Service.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.Interactions;

public sealed class InteractionServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private InteractionService CreateService()
    {
        var db = _database.CreateDbContext();
        return new InteractionService(db, new SettingsService(db), _clock);
    }

    private async Task<ContactDto> CreateContactAsync()
    {
        var project = await new ProjectService(_database.CreateDbContext(), _clock).CreateAsync(new CreateProjectRequest("Lila", "#ec4899"));
        return await new ContactService(_database.CreateDbContext(), _clock).CreateAsync(project.Id, new CreateContactRequest("Tha Vida"));
    }

    [Fact]
    public async Task Preview_uses_the_saved_names_and_profiles_without_persisting()
    {
        await new ParserProfileService(_database.CreateDbContext(), new SettingsService(_database.CreateDbContext()), new FixedClock()).EnsureDefaultsAsync();
        await new SettingsService(_database.CreateDbContext()).UpdateMyNamesAsync(new MyNamesDto(["Victor"]));

        var preview = await CreateService().PreviewAsync(new("[18:15, 13/12/2026] Victor: Oi\n[18:16, 13/12/2026] Tha Vida: Olá"));

        Assert.Equal(InteractionChannel.WhatsApp, preview.SuggestedChannel);
        Assert.Equal<MessageSender?>([MessageSender.Me, MessageSender.Contact], preview.Messages.Select(m => m.Sender));
        await using var db = _database.CreateDbContext();
        Assert.False(await db.Interactions.AnyAsync());
    }

    [Fact]
    public async Task Saved_conversation_keeps_order_original_text_and_takes_its_date_from_the_messages()
    {
        var contact = await CreateContactAsync();
        var sentAt = new DateTime(2026, 12, 10, 9, 30, 0);

        await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(
            InteractionChannel.Instagram, RawText: "colado", Messages: [new(MessageSender.Me, null, "Oi"), new(MessageSender.Contact, sentAt, "Olá")]));

        var saved = Assert.Single(await CreateService().ListAsync(contact.ProjectId, contact.Id));
        Assert.Equal(["Oi", "Olá"], saved.Messages.Select(m => m.Text));
        Assert.Equal("colado", saved.RawText);
        Assert.Equal(sentAt, saved.OccurredAt);
    }

    [Fact]
    public async Task Editing_replaces_the_messages_and_keeps_the_original_text()
    {
        var contact = await CreateContactAsync();
        var saved = await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(
            InteractionChannel.Instagram, RawText: "colado", Messages: [new(MessageSender.Me, null, "Que horas?"), new(MessageSender.Me, null, "Fechado")]));

        await CreateService().UpdateAsync(contact.ProjectId, contact.Id, saved.Id, new(
            InteractionChannel.Instagram, Summary: "Reunião marcada",
            Messages: [new(MessageSender.Me, null, "Que horas?"), new(MessageSender.Contact, null, "14:00"), new(MessageSender.Me, null, "Fechado")]));

        var edited = Assert.Single(await CreateService().ListAsync(contact.ProjectId, contact.Id));
        Assert.Equal(["Que horas?", "14:00", "Fechado"], edited.Messages.Select(m => m.Text));
        Assert.Equal("colado", edited.RawText);
        Assert.Equal("Reunião marcada", edited.Summary);
        Assert.Equal(saved.OccurredAt, edited.OccurredAt);
        await using var db = _database.CreateDbContext();
        Assert.Equal(3, await db.Messages.CountAsync());
    }

    [Fact]
    public async Task Empty_interactions_are_rejected()
    {
        var contact = await CreateContactAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(contact.ProjectId, contact.Id, new(InteractionChannel.Call, Summary: "  ")));
    }

    [Fact]
    public async Task Interactions_are_only_reachable_through_their_own_contact_and_project()
    {
        var contact = await CreateContactAsync();
        var saved = await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(InteractionChannel.Call, Summary: "Ligação"));

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().DeleteAsync(contact.ProjectId + 1, contact.Id, saved.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListAsync(contact.ProjectId, contact.Id + 1));
    }

    [Fact]
    public async Task Deleting_removes_the_interaction_and_its_messages()
    {
        var contact = await CreateContactAsync();
        var saved = await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(InteractionChannel.WhatsApp, Messages: [new(MessageSender.Me, null, "Oi")]));

        await CreateService().DeleteAsync(contact.ProjectId, contact.Id, saved.Id);

        await using var db = _database.CreateDbContext();
        Assert.False(await db.Messages.AnyAsync());
    }

    [Fact]
    public async Task History_brings_the_interactions_and_the_stage_changes()
    {
        var contact = await CreateContactAsync();
        await using var db = _database.CreateDbContext();
        var target = await db.PipelineStages.SingleAsync(s => s.Name == "Prospectado");
        _clock.UtcNow = _clock.UtcNow.AddMinutes(5);
        await new ContactService(_database.CreateDbContext(), _clock).MoveToStageAsync(contact.ProjectId, contact.Id, new(
            target.Id, new(InteractionChannel.WhatsApp, Messages: [new(MessageSender.Me, null, "Oi")])));

        var history = await CreateService().GetHistoryAsync(contact.ProjectId, contact.Id);

        Assert.Equal(["Prospectado", "Prospectar"], history.Transitions.Select(t => t.ToStageName));
        Assert.Equal(Assert.Single(history.Interactions).Id, history.Transitions[0].InteractionId);
    }

    [Fact]
    public async Task Recent_interactions_come_newest_first_with_the_last_message()
    {
        var contact = await CreateContactAsync();
        await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(InteractionChannel.Call, new DateTime(2026, 12, 1), Summary: "Ligação"));
        await CreateService().CreateAsync(contact.ProjectId, contact.Id, new(
            InteractionChannel.WhatsApp, new DateTime(2026, 12, 5), Messages: [new(MessageSender.Me, null, "Oi"), new(MessageSender.Contact, null, "Olá")]));

        var recent = await CreateService().ListRecentAsync(contact.ProjectId);

        Assert.Equal([InteractionChannel.WhatsApp, InteractionChannel.Call], recent.Select(r => r.Channel));
        Assert.Equal(("Tha Vida", "Olá", 2), (recent[0].ContactName, recent[0].LastText, recent[0].MessageCount));
        Assert.Null(recent[1].LastText);
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListRecentAsync(contact.ProjectId + 1));
    }
}
