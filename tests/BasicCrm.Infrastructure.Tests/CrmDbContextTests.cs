using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Infrastructure.Tests;

public sealed class CrmDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public CrmDbContextTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        using var dbContext = CreateDbContext();
        dbContext.Database.Migrate();
    }

    public void Dispose() => _connection.Dispose();

    private CrmDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<CrmDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public async Task Contact_custom_fields_round_trip_as_json()
    {
        int contactId;
        await using (var dbContext = CreateDbContext())
        {
            var contact = await SeedContactAsync(dbContext);
            contact.CustomFields["area_atuacao"] = JsonSerializer.SerializeToElement("Família");
            contact.CustomFields["valor_proposta"] = JsonSerializer.SerializeToElement(2500);
            await dbContext.SaveChangesAsync();
            contactId = contact.Id;
        }

        await using (var dbContext = CreateDbContext())
        {
            var contact = await dbContext.Contacts.SingleAsync(c => c.Id == contactId);

            Assert.Equal("Família", contact.CustomFields["area_atuacao"].GetString());
            Assert.Equal(2500, contact.CustomFields["valor_proposta"].GetInt32());
        }
    }

    [Fact]
    public async Task Changing_a_custom_field_value_is_detected_and_saved()
    {
        int contactId;
        await using (var dbContext = CreateDbContext())
        {
            var contact = await SeedContactAsync(dbContext);
            contactId = contact.Id;
        }

        await using (var dbContext = CreateDbContext())
        {
            var contact = await dbContext.Contacts.SingleAsync(c => c.Id == contactId);
            contact.CustomFields["tem_site"] = JsonSerializer.SerializeToElement(true);
            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = CreateDbContext())
        {
            var contact = await dbContext.Contacts.SingleAsync(c => c.Id == contactId);
            Assert.True(contact.CustomFields["tem_site"].GetBoolean());
        }
    }

    [Fact]
    public async Task Deleting_a_project_removes_its_stages_contacts_and_interactions()
    {
        await using (var dbContext = CreateDbContext())
        {
            var contact = await SeedContactAsync(dbContext);
            contact.Interactions.Add(new Interaction
            {
                Channel = InteractionChannel.WhatsApp,
                Messages = [new Message { Sender = MessageSender.Contact, Text = "Oi!" }],
            });
            await dbContext.SaveChangesAsync();

            dbContext.Projects.Remove(await dbContext.Projects.SingleAsync());
            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = CreateDbContext())
        {
            Assert.Empty(dbContext.PipelineStages);
            Assert.Empty(dbContext.Contacts);
            Assert.Empty(dbContext.Interactions);
            Assert.Empty(dbContext.Messages);
        }
    }

    [Fact]
    public async Task Stage_transition_history_survives_stage_removal()
    {
        await using (var dbContext = CreateDbContext())
        {
            var contact = await SeedContactAsync(dbContext);
            var temporaryStage = new PipelineStage { ProjectId = contact.ProjectId, Name = "Temporária", Color = "#000", Order = 9 };
            dbContext.PipelineStages.Add(temporaryStage);
            await dbContext.SaveChangesAsync();

            dbContext.StageTransitions.Add(new StageTransition
            {
                ContactId = contact.Id,
                ToStageId = temporaryStage.Id,
                ToStageName = temporaryStage.Name,
            });
            await dbContext.SaveChangesAsync();

            dbContext.PipelineStages.Remove(temporaryStage);
            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = CreateDbContext())
        {
            var transition = await dbContext.StageTransitions.SingleAsync();
            Assert.Null(transition.ToStageId);
            Assert.Equal("Temporária", transition.ToStageName);
        }
    }

    [Fact]
    public async Task Enums_are_stored_as_text()
    {
        await using var dbContext = CreateDbContext();
        var contact = await SeedContactAsync(dbContext);
        dbContext.Interactions.Add(new Interaction { ContactId = contact.Id, Channel = InteractionChannel.Instagram });
        await dbContext.SaveChangesAsync();

        var storedChannel = await dbContext.Database
            .SqlQueryRaw<string>("SELECT Channel AS Value FROM Interactions")
            .SingleAsync();

        Assert.Equal("Instagram", storedChannel);
    }

    [Fact]
    public async Task System_timestamps_come_back_as_utc_and_conversation_times_as_wall_clock()
    {
        var createdAt = new DateTime(2026, 12, 13, 21, 15, 0, DateTimeKind.Utc);
        var sentAt = new DateTime(2026, 12, 13, 18, 15, 0);
        int contactId;
        await using (var dbContext = CreateDbContext())
        {
            var contact = await SeedContactAsync(dbContext);
            contact.CreatedAt = createdAt;
            contact.Interactions.Add(new Interaction
            {
                OccurredAt = sentAt,
                Messages = [new Message { Sender = MessageSender.Me, Text = "Oi", SentAt = sentAt }],
            });
            await dbContext.SaveChangesAsync();
            contactId = contact.Id;
        }

        await using (var dbContext = CreateDbContext())
        {
            var contact = await dbContext.Contacts.SingleAsync(c => c.Id == contactId);
            var message = await dbContext.Messages.SingleAsync();

            Assert.Equal(DateTimeKind.Utc, contact.CreatedAt.Kind);
            Assert.Equal(createdAt, contact.CreatedAt);
            Assert.Equal(DateTimeKind.Unspecified, message.SentAt!.Value.Kind);
            Assert.Equal(sentAt, message.SentAt.Value);
        }
    }

    private static async Task<Contact> SeedContactAsync(CrmDbContext dbContext)
    {
        var stage = new PipelineStage { Name = "Prospectar", Color = "#a3a3a3", Order = 1 };
        var project = new Project { Name = "Lila", Color = "#6366f1", Stages = [stage] };
        var contact = new Contact { Name = "Fulano", Project = project, Stage = stage };

        dbContext.Contacts.Add(contact);
        await dbContext.SaveChangesAsync();
        return contact;
    }
}
