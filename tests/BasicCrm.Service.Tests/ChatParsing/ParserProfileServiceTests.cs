using BasicCrm.Service.ChatParsing;
using BasicCrm.Service.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.ChatParsing;

public sealed class ParserProfileServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Default_profiles_are_created_once_and_keep_user_changes()
    {
        await new ParserProfileService(_database.CreateDbContext()).EnsureDefaultsAsync();
        await using (var db = _database.CreateDbContext())
        {
            (await db.ParserProfiles.OrderBy(p => p.Priority).FirstAsync()).Enabled = false;
            await db.SaveChangesAsync();
        }

        await new ParserProfileService(_database.CreateDbContext()).EnsureDefaultsAsync();

        await using var check = _database.CreateDbContext();
        Assert.Equal(DefaultParserProfiles.Create().Count, await check.ParserProfiles.CountAsync());
        Assert.Equal(1, await check.ParserProfiles.CountAsync(p => !p.Enabled));
    }
}
