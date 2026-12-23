using System.IO.Compression;
using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;
using BasicCrm.Service.Settings;
using BasicCrm.Service.Tests.Support;

namespace BasicCrm.Service.Tests.Backups;

public sealed class BackupServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly FakeSnapshot _snapshot = new();
    private readonly FakeDestination _local = new(BackupLocation.Local);
    private readonly FakeDestination _drive = new(BackupLocation.GoogleDrive);
    private readonly BackupGate _gate = new();
    private readonly FixedClock _clock = new();

    public void Dispose() => _database.Dispose();

    private BackupService CreateService() =>
        new(new SettingsService(_database.CreateDbContext()), _snapshot, [_local, _drive], _gate, _clock);

    [Fact]
    public async Task Backup_is_a_zip_with_the_database_sent_to_every_available_destination()
    {
        var run = await CreateService().RunAsync();

        Assert.True(run.Succeeded);
        Assert.Equal("basic-crm_2026-12-13_12-00-00.zip", run.FileName);
        var stored = Assert.Single(_local.Files);
        Assert.Equal(_drive.Files.Single().Value, stored.Value);
        using var zip = new ZipArchive(new MemoryStream(stored.Value));
        using var reader = new StreamReader(zip.GetEntry("crm.db")!.Open());
        Assert.Equal("banco 1", await reader.ReadToEndAsync());
        Assert.NotNull(zip.GetEntry("backup.json"));
    }

    [Fact]
    public async Task Unavailable_destination_is_skipped_and_a_failing_one_does_not_stop_the_others()
    {
        _drive.Available = false;
        Assert.True((await CreateService().RunAsync()).Succeeded);
        Assert.Empty(_drive.Files);

        _drive.Available = true;
        _drive.FailUploads = true;
        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        _clock.LocalNow = _clock.LocalNow.AddMinutes(1);
        var run = await CreateService().RunAsync();

        Assert.False(run.Succeeded);
        Assert.True(run.SavedSomewhere);
        Assert.Equal(2, _local.Files.Count);
        Assert.Equal("Drive fora do ar", run.Results.Single(r => r.Location == BackupLocation.GoogleDrive).Error);
        var lastRun = (await CreateService().GetOverviewAsync()).LastRun!;
        Assert.Equal(run.FileName, lastRun.FileName);
        Assert.Equal(run.Results, lastRun.Results);
    }

    [Fact]
    public async Task Only_the_most_recent_backups_are_kept()
    {
        await CreateService().UpdateSettingsAsync(BackupSettingsDto.Default with { KeepLast = 2 });

        for (var i = 0; i < 4; i++)
        {
            await CreateService().RunAsync();
            _clock.UtcNow = _clock.UtcNow.AddHours(1);
            _clock.LocalNow = _clock.LocalNow.AddHours(1);
        }

        Assert.Equal(["basic-crm_2026-12-13_14-00-00.zip", "basic-crm_2026-12-13_15-00-00.zip"], _local.Files.Keys.Order());
    }

    [Fact]
    public async Task Automatic_backup_runs_once_per_interval_and_retries_sooner_after_a_failure()
    {
        Assert.NotNull(await CreateService().RunIfDueAsync());
        _clock.UtcNow = _clock.UtcNow.AddHours(23);
        Assert.Null(await CreateService().RunIfDueAsync());

        _clock.UtcNow = _clock.UtcNow.AddHours(1);
        _snapshot.Fail = true;
        var failed = await CreateService().RunIfDueAsync();
        Assert.NotNull(failed?.Error);

        _snapshot.Fail = false;
        _clock.UtcNow = _clock.UtcNow.AddMinutes(59);
        Assert.Null(await CreateService().RunIfDueAsync());
        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        Assert.True((await CreateService().RunIfDueAsync())?.Succeeded);
    }

    [Fact]
    public async Task Automatic_backup_can_be_turned_off()
    {
        await CreateService().UpdateSettingsAsync(BackupSettingsDto.Default with { AutoEnabled = false });

        Assert.Null(await CreateService().RunIfDueAsync());
        Assert.Null((await CreateService().GetOverviewAsync()).NextAutomaticRunAt);
    }

    [Theory]
    [InlineData(0, 15)]
    [InlineData(24 * 31, 15)]
    [InlineData(24, 0)]
    public async Task Settings_out_of_range_are_rejected(int intervalHours, int keepLast)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().UpdateSettingsAsync(new BackupSettingsDto(true, intervalHours, keepLast)));
    }

    [Fact]
    public async Task Restore_keeps_a_local_copy_of_the_current_data_before_replacing_it()
    {
        var backup = await CreateService().RunAsync();
        _snapshot.Content = "banco 2";
        _clock.LocalNow = _clock.LocalNow.AddHours(1);

        var result = await CreateService().RestoreAsync(new(BackupLocation.GoogleDrive, backup.FileName!));

        Assert.Equal("banco 1", _snapshot.Restored);
        Assert.Equal("basic-crm_2026-12-13_13-00-00_antes-de-restaurar.zip", result.SafetyBackupFileName);
        Assert.Contains(result.SafetyBackupFileName!, _local.Files.Keys);
        Assert.DoesNotContain(result.SafetyBackupFileName!, _drive.Files.Keys);
        Assert.Equal(backup.FileName, (await CreateService().GetOverviewAsync()).LastRun?.FileName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Restore_does_not_bring_back_an_old_api_key(bool generateNewKey)
    {
        ApiKeyService ApiKeys() => new(new SettingsService(_database.CreateDbContext()), _clock);
        var oldKey = await ApiKeys().GenerateAsync();
        var oldKeySetting = await new SettingsService(_database.CreateDbContext()).GetRawAsync(ApiKeyService.SettingKey);
        var backup = await CreateService().RunAsync();
        var newKey = generateNewKey ? await ApiKeys().GenerateAsync() : null;
        if (!generateNewKey) await ApiKeys().RevokeAsync();
        _snapshot.SimulateRestoredData = () =>
            new SettingsService(_database.CreateDbContext()).SetRawAsync(ApiKeyService.SettingKey, oldKeySetting);

        await CreateService().RestoreAsync(new(BackupLocation.Local, backup.FileName!));

        Assert.False(await ApiKeys().IsValidAsync(oldKey.Key));
        Assert.Equal(generateNewKey, await ApiKeys().IsValidAsync(newKey?.Key));
    }

    [Fact]
    public async Task A_restore_that_fails_midway_does_not_bring_back_an_old_api_key()
    {
        ApiKeyService ApiKeys() => new(new SettingsService(_database.CreateDbContext()), _clock);
        var oldKey = await ApiKeys().GenerateAsync();
        var oldKeySetting = await new SettingsService(_database.CreateDbContext()).GetRawAsync(ApiKeyService.SettingKey);
        var backup = await CreateService().RunAsync();
        await ApiKeys().RevokeAsync();
        _snapshot.SimulateRestoredData = async () =>
        {
            await new SettingsService(_database.CreateDbContext()).SetRawAsync(ApiKeyService.SettingKey, oldKeySetting);
            throw new InvalidOperationException("migração falhou");
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().RestoreAsync(new(BackupLocation.Local, backup.FileName!)));

        Assert.False(await ApiKeys().IsValidAsync(oldKey.Key));
    }

    [Fact]
    public async Task Restore_is_refused_when_the_current_data_cannot_be_saved_first()
    {
        var backup = await CreateService().RunAsync();
        _local.FailUploads = true;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().RestoreAsync(new(BackupLocation.GoogleDrive, backup.FileName!)));
        Assert.Null(_snapshot.Restored);
    }

    [Fact]
    public async Task Restore_rejects_a_file_that_is_not_a_backup()
    {
        _local.Files["basic-crm_falso.zip"] = "não é zip"u8.ToArray();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().RestoreAsync(new(BackupLocation.Local, "basic-crm_falso.zip")));
    }

    [Fact]
    public async Task List_merges_destinations_newest_first_and_reports_the_ones_that_fail()
    {
        await CreateService().RunAsync();
        _clock.LocalNow = _clock.LocalNow.AddHours(1);
        _drive.Available = false;
        await CreateService().RunAsync();
        _drive.Available = true;
        _drive.FailLists = true;

        var list = await CreateService().ListAsync();

        Assert.Equal(2, list.Files.Count);
        Assert.All(list.Files, file => Assert.Equal(BackupLocation.Local, file.Location));
        Assert.Equal(BackupLocation.GoogleDrive, Assert.Single(list.Errors).Location);
    }

    private sealed class FakeSnapshot : IDatabaseSnapshot
    {
        public string Content { get; set; } = "banco 1";
        public bool Fail { get; set; }
        public string? Restored { get; private set; }
        public Func<Task>? SimulateRestoredData { get; set; }

        public Task CreateAsync(string destinationFile, CancellationToken cancellationToken)
        {
            if (Fail) throw new IOException("disco cheio");
            return File.WriteAllTextAsync(destinationFile, Content, cancellationToken);
        }

        public async Task RestoreAsync(string sourceFile, CancellationToken cancellationToken)
        {
            Restored = await File.ReadAllTextAsync(sourceFile, cancellationToken);
            if (SimulateRestoredData is not null) await SimulateRestoredData();
        }
    }

    private sealed class FakeDestination(BackupLocation location) : IBackupDestination
    {
        private int _sequence;
        private readonly Dictionary<string, DateTime> _createdAt = [];

        public Dictionary<string, byte[]> Files { get; } = [];
        public bool Available { get; set; } = true;
        public bool FailUploads { get; set; }
        public bool FailLists { get; set; }

        public BackupLocation Location => location;

        public Task<BackupDestinationInfo> DescribeAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new BackupDestinationInfo(Available, location.ToString()));

        public async Task UploadAsync(string filePath, string fileName, CancellationToken cancellationToken)
        {
            if (FailUploads) throw new IOException("Drive fora do ar");
            Files[fileName] = await File.ReadAllBytesAsync(filePath, cancellationToken);
            _createdAt[fileName] = new DateTime(2026, 1, 1).AddMinutes(_sequence++);
        }

        public Task<IReadOnlyList<StoredBackup>> ListAsync(CancellationToken cancellationToken)
        {
            if (FailLists) throw new IOException("sem conexão");
            IReadOnlyList<StoredBackup> files = Files
                .Select(file => new StoredBackup(file.Key, file.Key, _createdAt.GetValueOrDefault(file.Key), file.Value.Length))
                .ToList();
            return Task.FromResult(files);
        }

        public Task DownloadAsync(string backupId, string destinationFile, CancellationToken cancellationToken) =>
            File.WriteAllBytesAsync(destinationFile, Files[backupId], cancellationToken);

        public Task DeleteAsync(string backupId, CancellationToken cancellationToken)
        {
            Files.Remove(backupId);
            return Task.CompletedTask;
        }
    }
}
