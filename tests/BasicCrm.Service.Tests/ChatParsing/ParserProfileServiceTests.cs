using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing;
using BasicCrm.Service.Common;
using BasicCrm.Service.Settings;
using BasicCrm.Service.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.ChatParsing;

public sealed class ParserProfileServiceTests : IDisposable
{
    private const string CustomPattern = @"^(?<date>\d{4}-\d{2}-\d{2}) (?<time>\d{2}:\d{2}) <(?<sender>[^>]+)> (?<text>.*)$";

    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private ParserProfileService CreateService() =>
        new(_database.CreateDbContext(), new SettingsService(_database.CreateDbContext()), new FixedClock());

    private static ParserProfileInput CustomInput(string name = "Chat do site") =>
        new(name, ConversationFormat.WhatsApp, CustomPattern, "yyyy-MM-dd");

    [Fact]
    public async Task Default_profiles_are_created_once_and_keep_user_changes()
    {
        await CreateService().EnsureDefaultsAsync();
        await using (var db = _database.CreateDbContext())
        {
            (await db.ParserProfiles.OrderBy(p => p.Priority).FirstAsync()).Enabled = false;
            await db.SaveChangesAsync();
        }

        await CreateService().EnsureDefaultsAsync();

        await using var check = _database.CreateDbContext();
        Assert.Equal(DefaultParserProfiles.Create().Count, await check.ParserProfiles.CountAsync());
        Assert.Equal(1, await check.ParserProfiles.CountAsync(p => !p.Enabled));
    }

    [Fact]
    public async Task A_default_profile_missing_from_the_database_is_added_after_the_existing_ones()
    {
        await CreateService().EnsureDefaultsAsync();
        await using (var db = _database.CreateDbContext())
        {
            db.ParserProfiles.Remove(await db.ParserProfiles.SingleAsync(p => p.DefaultKey == "whatsapp-web"));
            await db.SaveChangesAsync();
        }

        await CreateService().EnsureDefaultsAsync();

        var profiles = await CreateService().ListAsync();
        Assert.Equal("WhatsApp Web", profiles[^1].Name);
        Assert.Equal(profiles.Count, profiles.Select(p => p.Priority).Distinct().Count());
    }

    [Fact]
    public async Task Custom_profile_is_created_at_the_end_and_used_by_the_parser()
    {
        await CreateService().EnsureDefaultsAsync();

        var created = await CreateService().CreateAsync(CustomInput());

        var profiles = await CreateService().ListAsync();
        Assert.Equal(created.Id, profiles[^1].Id);
        Assert.False(created.IsDefault);

        await using var db = _database.CreateDbContext();
        var parsed = ConversationParser.Parse("2026-12-20 10:15 <Ana> Oi!", await db.ParserProfiles.ToListAsync(), [], DateTime.Now);
        Assert.Equal("Chat do site", parsed.ProfileName);
        Assert.Equal(new DateTime(2026, 12, 20, 10, 15, 0), Assert.Single(parsed.Messages).SentAt);
    }

    [Theory]
    [InlineData(@"^(?<time>\d+", "expressão regular válida")]
    [InlineData(@"^(?<time>\d{2}:\d{2}) (?<text>.*)$", "(?<date>…), (?<sender>…)")]
    public async Task Invalid_patterns_are_rejected_with_a_clear_message(string pattern, string expectedMessage)
    {
        var input = CustomInput() with { Pattern = pattern };

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(input));

        Assert.Contains(expectedMessage, error.Message);
    }

    [Theory]
    [InlineData("d/M")]
    [InlineData("dd/MM/yyyy HH:mm")]
    [InlineData("qualquer")]
    public async Task Invalid_date_formats_are_rejected(string dateFormat)
    {
        var input = CustomInput() with { DateFormat = $"d/M/yyyy; {dateFormat}" };

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(input));
    }

    [Fact]
    public async Task Date_formats_are_trimmed_and_names_must_be_unique()
    {
        var created = await CreateService().CreateAsync(CustomInput() with { DateFormat = " yyyy-MM-dd ;; d/M/yyyy " });

        Assert.Equal("yyyy-MM-dd;d/M/yyyy", created.DateFormat);
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(CustomInput("chat DO site")));
    }

    [Fact]
    public async Task Default_profile_can_be_changed_and_restored_but_not_deleted()
    {
        await CreateService().EnsureDefaultsAsync();
        var whatsApp = (await CreateService().ListAsync()).Single(p => p.Name == "WhatsApp Web");

        var changed = await CreateService().UpdateAsync(whatsApp.Id, CustomInput("Meu WhatsApp") with { Enabled = false });
        Assert.True(changed.DiffersFromDefault);

        var restored = await CreateService().RestoreDefaultAsync(whatsApp.Id);
        Assert.Equal(whatsApp with { Enabled = false }, restored);
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(whatsApp.Id));
    }

    [Fact]
    public async Task Custom_profile_can_be_deleted_but_not_restored()
    {
        var created = await CreateService().CreateAsync(CustomInput());

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().RestoreDefaultAsync(created.Id));
        await CreateService().DeleteAsync(created.Id);

        Assert.Empty(await CreateService().ListAsync());
    }

    [Fact]
    public async Task Reorder_sets_the_priorities_and_requires_every_profile()
    {
        await CreateService().EnsureDefaultsAsync();
        var ids = (await CreateService().ListAsync()).Select(p => p.Id).Reverse().ToList();

        var reordered = await CreateService().ReorderAsync(new(ids));

        Assert.Equal(ids, reordered.Select(p => p.Id));
        Assert.Equal([1, 2, 3, 4], reordered.Select(p => p.Priority));
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().ReorderAsync(new(ids.Skip(1).ToList())));
    }

    [Fact]
    public async Task Test_reads_the_text_with_the_draft_profile_without_saving_it()
    {
        await new SettingsService(_database.CreateDbContext()).UpdateMyNamesAsync(new(["Victor"]));

        var result = await CreateService().TestAsync(new(
            ConversationFormat.WhatsApp, CustomPattern, "yyyy-MM-dd",
            "2026-12-20 10:15 <Victor> Oi!\n2026-12-20 10:16 <Ana> Olá\nlinha solta"));

        Assert.Equal(3, result.RecognizedLines);
        Assert.Equal(3, result.TotalLines);
        Assert.Equal<MessageSender?>([MessageSender.Me, MessageSender.Contact], result.Messages.Select(m => m.Sender));
        Assert.Equal("Olá\nlinha solta", result.Messages[1].Text);
        Assert.Empty(await CreateService().ListAsync());
    }

    [Fact]
    public async Task Test_reports_a_pattern_that_takes_too_long()
    {
        var slowPattern = @"^(?<time>(a+)+)$(?<date>)(?<sender>)(?<text>)";
        var text = new string('a', 40) + "!";

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().TestAsync(new(ConversationFormat.WhatsApp, slowPattern, null, text)));

        Assert.Contains("demorou demais", error.Message);
    }
}
