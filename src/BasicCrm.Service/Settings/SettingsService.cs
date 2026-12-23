using System.Text.Json;
using System.Text.Json.Serialization;
using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Settings;

public record MyNamesDto(IReadOnlyList<string> Names);

public class SettingsService(ICrmDbContext db)
{
    private const string MyNamesKey = "conversation.myNames";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<MyNamesDto> GetMyNamesAsync(CancellationToken cancellationToken = default)
    {
        var names = await GetAsync<List<string>>(MyNamesKey, cancellationToken);
        return new MyNamesDto(names ?? []);
    }

    public async Task<MyNamesDto> UpdateMyNamesAsync(MyNamesDto request, CancellationToken cancellationToken = default)
    {
        var names = request.Names
            .Select(name => RequiredText.Normalize(name, "Nome", 160))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        await SetAsync(MyNamesKey, names, cancellationToken);
        return new MyNamesDto(names);
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(s => s.Key == key, cancellationToken);
        return setting is null ? default : JsonSerializer.Deserialize<T>(setting.Value, JsonOptions);
    }

    public async Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions);

        var setting = await db.Settings.SingleOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null) db.Settings.Add(new Setting { Key = key, Value = json });
        else setting.Value = json;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetRawAsync(string key, CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(s => s.Key == key, cancellationToken);
        return setting?.Value;
    }

    /// <summary>Grava o valor já serializado; <c>null</c> remove a configuração.</summary>
    public async Task SetRawAsync(string key, string? value, CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            await RemoveAsync(key, cancellationToken);
            return;
        }

        var setting = await db.Settings.SingleOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null) db.Settings.Add(new Setting { Key = key, Value = value });
        else setting.Value = value;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.SingleOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
            return;

        db.Settings.Remove(setting);
        await db.SaveChangesAsync(cancellationToken);
    }
}
