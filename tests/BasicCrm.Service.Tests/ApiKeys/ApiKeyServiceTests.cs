using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.ApiKeys;

public sealed class ApiKeyServiceTests
{
    private readonly InMemoryApiKeyStore _store = new();
    private readonly FixedClock _clock = new();

    private ApiKeyService CreateService() => new(_store, _clock);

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
        Assert.NotEqual(generated.Key, _store.Stored!.Hash);
        Assert.DoesNotContain(generated.Key, _store.Stored.Hash);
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

    private sealed class InMemoryApiKeyStore : IApiKeyStore
    {
        public StoredApiKey? Stored { get; private set; }

        public Task<StoredApiKey?> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Stored);

        public Task SaveAsync(StoredApiKey key, CancellationToken cancellationToken)
        {
            Stored = key;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(CancellationToken cancellationToken)
        {
            Stored = null;
            return Task.CompletedTask;
        }
    }
}
