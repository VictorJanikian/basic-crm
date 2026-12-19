using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Settings;

public record MyNamesDto(IReadOnlyList<string> Names);

public class SettingsService(ICrmDbContext db)
{
    private const string MyNamesKey = "conversation.myNames";

    public async Task<MyNamesDto> GetMyNamesAsync(CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(s => s.Key == MyNamesKey, cancellationToken);
        return new MyNamesDto(setting is null ? [] : JsonSerializer.Deserialize<List<string>>(setting.Value) ?? []);
    }

    public async Task<MyNamesDto> UpdateMyNamesAsync(MyNamesDto request, CancellationToken cancellationToken = default)
    {
        var names = request.Names
            .Select(name => RequiredText.Normalize(name, "Nome", 160))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var value = JsonSerializer.Serialize(names);

        var setting = await db.Settings.SingleOrDefaultAsync(s => s.Key == MyNamesKey, cancellationToken);
        if (setting is null) db.Settings.Add(new Setting { Key = MyNamesKey, Value = value });
        else setting.Value = value;

        await db.SaveChangesAsync(cancellationToken);
        return new MyNamesDto(names);
    }
}
