using System.IO.Compression;
using BasicCrm.Entities;
using BasicCrm.Infrastructure.Backups;
using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service;
using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BasicCrm.Infrastructure.Tests;

public sealed class BackupTests : IAsyncLifetime
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("basiccrm-tests-");
    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:Path"] = Path.Combine(_folder.FullName, "crm.db") })
            .Build();
        _services = new ServiceCollection().AddInfrastructure(configuration).AddServices().BuildServiceProvider();
        await _services.InitializeDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        SqliteConnection.ClearAllPools();
        _folder.Delete(recursive: true);
    }

    [Fact]
    public async Task Backup_saved_locally_can_be_restored_over_newer_data()
    {
        await AddProjectAsync("Lila");
        var backup = await RunInScopeAsync(service => service.RunAsync());
        await AddProjectAsync("Sites Advocacia");
        await Task.Delay(TimeSpan.FromSeconds(1.1)); // o nome do arquivo tem precisão de segundos
        var latest = await RunInScopeAsync(service => service.RunAsync());

        var result = await RunInScopeAsync(service => service.RestoreAsync(new(BackupLocation.Local, backup.FileName!)));

        Assert.Equal(["Lila"], await ProjectNamesAsync());
        var localFiles = Directory.GetFiles(Path.Combine(_folder.FullName, "backups")).Select(Path.GetFileName);
        Assert.Contains(result.SafetyBackupFileName, localFiles);
        Assert.Contains(backup.FileName, localFiles);
        var overview = await RunInScopeAsync(service => service.GetOverviewAsync());
        Assert.Equal(latest.FileName, overview.LastRun?.FileName);
    }

    [Fact]
    public async Task Api_key_stays_out_of_backups_so_a_restore_cannot_revive_a_revoked_one()
    {
        var oldKey = await RunInScopeAsync<ApiKeyService, GeneratedApiKeyDto>(service => service.GenerateAsync());
        var backup = await RunInScopeAsync(service => service.RunAsync());
        var newKey = await RunInScopeAsync<ApiKeyService, GeneratedApiKeyDto>(service => service.GenerateAsync());

        await RunInScopeAsync(service => service.RestoreAsync(new(BackupLocation.Local, backup.FileName!)));

        Assert.False(await RunInScopeAsync<ApiKeyService, bool>(service => service.IsValidAsync(oldKey.Key)));
        Assert.True(await RunInScopeAsync<ApiKeyService, bool>(service => service.IsValidAsync(newKey.Key)));
        Assert.True(File.Exists(Path.Combine(_folder.FullName, "api-key.json")));

        await RunInScopeAsync<ApiKeyService, bool>(async service => { await service.RevokeAsync(); return true; });
        Assert.False(await RunInScopeAsync<ApiKeyService, bool>(service => service.IsValidAsync(newKey.Key)));
    }

    [Fact]
    public async Task Restoring_a_database_that_is_not_from_the_crm_is_refused_and_keeps_the_data()
    {
        await AddProjectAsync("Lila");
        var foreign = Path.Combine(_folder.FullName, "outro.db");
        await using (var connection = new SqliteConnection($"Data Source={foreign};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE Notas (Texto TEXT)";
            await command.ExecuteNonQueryAsync();
        }

        var snapshot = _services.GetRequiredService<IDatabaseSnapshot>();
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => snapshot.RestoreAsync(foreign, CancellationToken.None));

        Assert.Contains("não é um backup", error.Message);
        Assert.Equal(["Lila"], await ProjectNamesAsync());
    }

    [Fact]
    public async Task Backup_from_a_newer_version_is_refused()
    {
        var snapshot = _services.GetRequiredService<IDatabaseSnapshot>();
        var copy = Path.Combine(_folder.FullName, "futuro.db");
        await snapshot.CreateAsync(copy, CancellationToken.None);
        await using (var connection = new SqliteConnection($"Data Source={copy};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO __EFMigrationsHistory VALUES ('29991231000000_Futuro', '99.0')";
            await command.ExecuteNonQueryAsync();
        }

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => snapshot.RestoreAsync(copy, CancellationToken.None));

        Assert.Contains("versão mais nova", error.Message);
    }

    [Fact]
    public async Task Backup_zip_holds_a_readable_copy_of_the_database()
    {
        await AddProjectAsync("Lila");
        var backup = await RunInScopeAsync(service => service.RunAsync());

        var zipPath = Path.Combine(_folder.FullName, "backups", backup.FileName!);
        var extracted = Path.Combine(_folder.FullName, "extraido.db");
        using (var zip = ZipFile.OpenRead(zipPath)) zip.GetEntry(BackupService.DatabaseEntryName)!.ExtractToFile(extracted);

        await using var connection = new SqliteConnection($"Data Source={extracted};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name FROM Projects";
        Assert.Equal("Lila", await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Local_destination_does_not_touch_files_outside_its_folder()
    {
        var local = new LocalBackupDestination(_services.GetRequiredService<DatabaseOptions>());

        await Assert.ThrowsAsync<NotFoundException>(() => local.DeleteAsync(@"..\crm.db", CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => local.DeleteAsync("crm.db", CancellationToken.None));
    }

    private async Task<TResult> RunInScopeAsync<TService, TResult>(Func<TService, Task<TResult>> action) where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private async Task<T> RunInScopeAsync<T>(Func<BackupService, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<BackupService>());
    }

    private async Task AddProjectAsync(string name)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        db.Projects.Add(new Project { Name = name, Color = "#3B82F6" });
        await db.SaveChangesAsync();
    }

    private async Task<List<string>> ProjectNamesAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Projects.Select(p => p.Name).ToListAsync();
    }
}
