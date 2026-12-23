using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Settings;
using BasicCrm.Service.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.ApiKeys;

public sealed class ApiKeyServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private ApiKeyService CreateService() => new(new SettingsService(_database.CreateDbContext()), _clock);

    [Fact]
    public async Task Without_a_generated_key_nothing_is_accepted()
    {
        var status = await CreateService().GetStatusAsync();

        Assert.False(status.Configured);
        Assert.False(await CreateService().IsValidAsync("bcrm_qualquer"));
        Assert.False(await CreateService().IsValidAsync(null));
    }

    [Fact]
    public async Task A_generated_key_is_accepted_and_only_its_hash_is_stored()
    {
        var generated = await CreateService().GenerateAsync();

        Assert.StartsWith("bcrm_", generated.Key);
        Assert.True(generated.Status.Configured);
        Assert.Equal(_clock.UtcNow, generated.Status.CreatedAt);
        Assert.Equal(generated.Key[^4..], generated.Status.Hint);
        Assert.True(await CreateService().IsValidAsync(generated.Key));
        Assert.True(await CreateService().IsValidAsync($"  {generated.Key} "));
        Assert.False(await CreateService().IsValidAsync(generated.Key + "x"));

        await using var db = _database.CreateDbContext();
        var setting = await db.Settings.SingleAsync(s => s.Key == "api.key");
        Assert.DoesNotContain(generated.Key, setting.Value);
    }

    [Fact]
    public async Task Generating_a_new_key_invalidates_the_previous_one()
    {
        var first = await CreateService().GenerateAsync();
        var second = await CreateService().GenerateAsync();

        Assert.NotEqual(first.Key, second.Key);
        Assert.False(await CreateService().IsValidAsync(first.Key));
        Assert.True(await CreateService().IsValidAsync(second.Key));
    }

    [Fact]
    public async Task Revoking_removes_the_key()
    {
        var generated = await CreateService().GenerateAsync();

        await CreateService().RevokeAsync();

        Assert.False((await CreateService().GetStatusAsync()).Configured);
        Assert.False(await CreateService().IsValidAsync(generated.Key));
    }
}
