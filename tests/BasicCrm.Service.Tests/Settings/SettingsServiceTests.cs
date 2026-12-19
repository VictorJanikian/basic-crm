using BasicCrm.Service.Settings;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.Settings;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private SettingsService CreateService() => new(_database.CreateDbContext());

    [Fact]
    public async Task My_names_start_empty_and_can_be_replaced()
    {
        Assert.Empty((await CreateService().GetMyNamesAsync()).Names);

        await CreateService().UpdateMyNamesAsync(new(["Victor"]));
        await CreateService().UpdateMyNamesAsync(new([" João ", "joão", "Victor J"]));

        Assert.Equal(["João", "Victor J"], (await CreateService().GetMyNamesAsync()).Names);
    }
}
