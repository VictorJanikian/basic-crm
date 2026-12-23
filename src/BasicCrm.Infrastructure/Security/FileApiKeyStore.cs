using System.Text.Json;
using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.ApiKeys;

namespace BasicCrm.Infrastructure.Security;

public class FileApiKeyStore(DatabaseOptions options) : IApiKeyStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string FilePath { get; } = Path.Combine(options.DataDirectory, "api-key.json");

    public async Task<StoredApiKey?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(FilePath))
            return null;

        await using var stream = File.OpenRead(FilePath);
        return await JsonSerializer.DeserializeAsync<StoredApiKey>(stream, JsonOptions, cancellationToken);
    }

    public async Task SaveAsync(StoredApiKey key, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(options.DataDirectory);
        var temporaryPath = FilePath + ".tmp";
        await File.WriteAllTextAsync(temporaryPath, JsonSerializer.Serialize(key, JsonOptions), cancellationToken);
        File.Move(temporaryPath, FilePath, overwrite: true);
    }

    public Task DeleteAsync(CancellationToken cancellationToken)
    {
        File.Delete(FilePath);
        return Task.CompletedTask;
    }
}
