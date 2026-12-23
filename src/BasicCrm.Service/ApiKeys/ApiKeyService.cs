using System.Security.Cryptography;
using System.Text;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Settings;

namespace BasicCrm.Service.ApiKeys;

public record ApiKeyStatusDto(bool Configured, DateTime? CreatedAt, string? Hint);

public record GeneratedApiKeyDto(string Key, ApiKeyStatusDto Status);

/// <summary>
/// Só o hash da chave é guardado: ela aparece uma única vez, ao ser gerada,
/// e não vaza junto com os backups do banco.
/// </summary>
public class ApiKeyService(SettingsService settings, IClock clock)
{
    private const string SettingKey = "api.key";
    private const string Prefix = "bcrm_";
    private const int RandomBytes = 32;
    private const int HintLength = 4;

    private record StoredApiKey(string Hash, DateTime CreatedAt, string Hint);

    public async Task<ApiKeyStatusDto> GetStatusAsync(CancellationToken cancellationToken = default) =>
        ToStatus(await settings.GetAsync<StoredApiKey>(SettingKey, cancellationToken));

    public async Task<GeneratedApiKeyDto> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var key = Prefix + Base64Url(RandomNumberGenerator.GetBytes(RandomBytes));
        var stored = new StoredApiKey(Hash(key), clock.UtcNow, key[^HintLength..]);
        await settings.SetAsync(SettingKey, stored, cancellationToken);
        return new GeneratedApiKeyDto(key, ToStatus(stored));
    }

    public Task RevokeAsync(CancellationToken cancellationToken = default) =>
        settings.RemoveAsync(SettingKey, cancellationToken);

    public async Task<bool> IsValidAsync(string? presentedKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(presentedKey))
            return false;

        var stored = await settings.GetAsync<StoredApiKey>(SettingKey, cancellationToken);
        if (stored is null)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(presentedKey.Trim())),
            Encoding.ASCII.GetBytes(stored.Hash));
    }

    private static ApiKeyStatusDto ToStatus(StoredApiKey? stored) =>
        stored is null ? new(false, null, null) : new(true, stored.CreatedAt, stored.Hint);

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
