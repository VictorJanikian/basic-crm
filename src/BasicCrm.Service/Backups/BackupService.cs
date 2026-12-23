using System.IO.Compression;
using System.Text.Json;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Common;
using BasicCrm.Service.Settings;

namespace BasicCrm.Service.Backups;

/// <summary>Impede que dois backups, ou um backup e uma restauração, rodem ao mesmo tempo.</summary>
public sealed class BackupGate
{
    internal SemaphoreSlim Semaphore { get; } = new(1, 1);
}

public class BackupService(
    SettingsService settings,
    IDatabaseSnapshot snapshot,
    IEnumerable<IBackupDestination> destinations,
    BackupGate gate,
    IClock clock)
{
    public const string FilePrefix = "basic-crm_";
    public const string DatabaseEntryName = "crm.db";
    private const string ManifestEntryName = "backup.json";
    private const string SettingsKey = "backup.settings";
    private const string LastRunKey = "backup.lastRun";

    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromHours(1);

    public async Task<BackupOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var backupSettings = await GetSettingsAsync(cancellationToken);
        var lastRun = await settings.GetAsync<BackupRunDto>(LastRunKey, cancellationToken);
        var described = new List<DestinationDto>();
        foreach (var destination in destinations)
        {
            var info = await destination.DescribeAsync(cancellationToken);
            described.Add(new DestinationDto(destination.Location, info.Available, info.Detail, info.Problem));
        }

        return new BackupOverviewDto(backupSettings, lastRun, NextAutomaticRunAt(backupSettings, lastRun), described);
    }

    public async Task<BackupSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        await settings.GetAsync<BackupSettingsDto>(SettingsKey, cancellationToken) ?? BackupSettingsDto.Default;

    public async Task<BackupSettingsDto> UpdateSettingsAsync(BackupSettingsDto request, CancellationToken cancellationToken = default)
    {
        if (request.IntervalHours is < 1 or > 24 * 30)
            throw new BusinessRuleException("O intervalo do backup automático deve ficar entre 1 hora e 30 dias.");
        if (request.KeepLast is < 1 or > 365)
            throw new BusinessRuleException("A quantidade de backups guardados deve ficar entre 1 e 365.");

        await settings.SetAsync(SettingsKey, request, cancellationToken);
        return request;
    }

    public async Task<BackupRunDto> RunAsync(CancellationToken cancellationToken = default)
    {
        await gate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            return await RunAndRecordAsync(BackupTrigger.Manual, cancellationToken);
        }
        finally
        {
            gate.Semaphore.Release();
        }
    }

    /// <returns>O backup feito, ou nulo quando ainda não era hora ou outro backup estava em andamento.</returns>
    public async Task<BackupRunDto?> RunIfDueAsync(CancellationToken cancellationToken = default)
    {
        if (!await gate.Semaphore.WaitAsync(0, cancellationToken)) return null;
        try
        {
            var backupSettings = await GetSettingsAsync(cancellationToken);
            var lastRun = await settings.GetAsync<BackupRunDto>(LastRunKey, cancellationToken);
            var nextRunAt = NextAutomaticRunAt(backupSettings, lastRun);
            if (nextRunAt is null || nextRunAt > clock.UtcNow) return null;

            return await RunAndRecordAsync(BackupTrigger.Automatic, cancellationToken);
        }
        finally
        {
            gate.Semaphore.Release();
        }
    }

    public async Task<BackupListDto> ListAsync(CancellationToken cancellationToken = default)
    {
        var files = new List<BackupFileDto>();
        var errors = new List<DestinationErrorDto>();
        foreach (var destination in destinations)
        {
            if (!(await destination.DescribeAsync(cancellationToken)).Available) continue;
            try
            {
                var stored = await destination.ListAsync(cancellationToken);
                files.AddRange(stored.Select(file => new BackupFileDto(destination.Location, file.Id, file.FileName, file.CreatedAt, file.SizeBytes)));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                errors.Add(new DestinationErrorDto(destination.Location, exception.Message));
            }
        }

        return new BackupListDto(files.OrderByDescending(file => file.CreatedAt).ToList(), errors);
    }

    public async Task<RestoreResultDto> RestoreAsync(RestoreBackupRequest request, CancellationToken cancellationToken = default)
    {
        var destination = destinations.SingleOrDefault(d => d.Location == request.Location)
            ?? throw new NotFoundException("Local de backup não encontrado.");

        await gate.Semaphore.WaitAsync(cancellationToken);
        var workFolder = Directory.CreateTempSubdirectory("basiccrm-restore-");
        try
        {
            var stored = (await destination.ListAsync(cancellationToken)).SingleOrDefault(file => file.Id == request.Id)
                ?? throw new NotFoundException("Backup não encontrado.");

            var zipPath = Path.Combine(workFolder.FullName, "backup.zip");
            await destination.DownloadAsync(stored.Id, zipPath, cancellationToken);
            var databasePath = ExtractDatabase(zipPath, workFolder.FullName);

            var safetyBackup = await CreateSafetyBackupAsync(cancellationToken);
            var lastRun = await settings.GetAsync<BackupRunDto>(LastRunKey, cancellationToken);
            var apiKey = await settings.GetRawAsync(ApiKeyService.SettingKey, cancellationToken);
            // O histórico de backups e a chave de API pertencem a esta instalação, não aos dados:
            // não podem voltar no tempo com eles (uma chave revogada não pode reviver). A chave é
            // regravada mesmo se a restauração falhar no meio, quando o banco já pode ter sido trocado.
            try
            {
                await snapshot.RestoreAsync(databasePath, cancellationToken);
            }
            finally
            {
                await settings.SetRawAsync(ApiKeyService.SettingKey, apiKey, CancellationToken.None);
            }
            if (lastRun is not null) await settings.SetAsync(LastRunKey, lastRun, CancellationToken.None);
            return new RestoreResultDto(stored.FileName, safetyBackup);
        }
        finally
        {
            workFolder.Delete(recursive: true);
            gate.Semaphore.Release();
        }
    }

    private DateTime? NextAutomaticRunAt(BackupSettingsDto backupSettings, BackupRunDto? lastRun)
    {
        if (!backupSettings.AutoEnabled) return null;
        if (lastRun is null) return clock.UtcNow;

        var interval = TimeSpan.FromHours(backupSettings.IntervalHours);
        var wait = lastRun.SavedSomewhere || interval < RetryAfterFailure ? interval : RetryAfterFailure;
        return lastRun.At + wait;
    }

    private async Task<BackupRunDto> RunAndRecordAsync(BackupTrigger trigger, CancellationToken cancellationToken)
    {
        var keepLast = (await GetSettingsAsync(cancellationToken)).KeepLast;
        var run = await CreateBackupAsync(trigger, destinations, keepLast, cancellationToken);
        await settings.SetAsync(LastRunKey, run, cancellationToken);
        return run;
    }

    /// <summary>Antes de restaurar, guarda neste computador uma cópia dos dados atuais, para poder voltar atrás.</summary>
    private async Task<string?> CreateSafetyBackupAsync(CancellationToken cancellationToken)
    {
        var local = destinations.Where(d => d.Location == BackupLocation.Local);
        var keepLast = (await GetSettingsAsync(cancellationToken)).KeepLast;
        var run = await CreateBackupAsync(BackupTrigger.BeforeRestore, local, keepLast, cancellationToken);
        if (!run.SavedSomewhere)
            throw new BusinessRuleException($"Não foi possível guardar uma cópia dos dados atuais, então nada foi restaurado. {run.Error ?? run.Results.FirstOrDefault()?.Error}".Trim());
        return run.FileName;
    }

    private async Task<BackupRunDto> CreateBackupAsync(
        BackupTrigger trigger, IEnumerable<IBackupDestination> targets, int keepLast, CancellationToken cancellationToken)
    {
        var at = clock.UtcNow;
        var fileName = $"{FilePrefix}{clock.LocalNow:yyyy-MM-dd_HH-mm-ss}{(trigger == BackupTrigger.BeforeRestore ? "_antes-de-restaurar" : "")}.zip";
        var workFolder = Directory.CreateTempSubdirectory("basiccrm-backup-");
        try
        {
            var zipPath = Path.Combine(workFolder.FullName, fileName);
            try
            {
                await CreateZipAsync(zipPath, workFolder.FullName, at, trigger, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return new BackupRunDto(at, trigger, null, $"Não foi possível copiar o banco de dados: {exception.Message}", []);
            }

            var results = new List<DestinationResultDto>();
            foreach (var destination in targets)
            {
                if (!(await destination.DescribeAsync(cancellationToken)).Available) continue;
                results.Add(await UploadAsync(destination, zipPath, fileName, keepLast, cancellationToken));
            }

            return new BackupRunDto(at, trigger, fileName, results.Count == 0 ? "Nenhum local de backup disponível." : null, results);
        }
        finally
        {
            workFolder.Delete(recursive: true);
        }
    }

    private async Task CreateZipAsync(string zipPath, string workFolder, DateTime at, BackupTrigger trigger, CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(workFolder, DatabaseEntryName);
        await snapshot.CreateAsync(databasePath, cancellationToken);

        await using var zip = await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create, cancellationToken);
        await zip.CreateEntryFromFileAsync(databasePath, DatabaseEntryName, CompressionLevel.Optimal, cancellationToken);

        var manifest = zip.CreateEntry(ManifestEntryName);
        await using var manifestStream = await manifest.OpenAsync(cancellationToken);
        var version = typeof(BackupService).Assembly.GetName().Version?.ToString();
        await JsonSerializer.SerializeAsync(manifestStream, new { app = "Basic CRM", version, createdAt = at, trigger = trigger.ToString() }, cancellationToken: cancellationToken);
    }

    private static async Task<DestinationResultDto> UploadAsync(
        IBackupDestination destination, string zipPath, string fileName, int keepLast, CancellationToken cancellationToken)
    {
        try
        {
            await destination.UploadAsync(zipPath, fileName, cancellationToken);
            var outdated = (await destination.ListAsync(cancellationToken))
                .OrderByDescending(file => file.CreatedAt)
                .ThenByDescending(file => file.FileName, StringComparer.Ordinal)
                .Skip(keepLast);
            foreach (var file in outdated) await destination.DeleteAsync(file.Id, cancellationToken);

            return new DestinationResultDto(destination.Location, true, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new DestinationResultDto(destination.Location, false, exception.Message);
        }
    }

    private static string ExtractDatabase(string zipPath, string workFolder)
    {
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var entry = zip.GetEntry(DatabaseEntryName)
                ?? throw new BusinessRuleException("Este arquivo não é um backup do Basic CRM.");
            var databasePath = Path.Combine(workFolder, "restored.db");
            entry.ExtractToFile(databasePath);
            return databasePath;
        }
        catch (InvalidDataException)
        {
            throw new BusinessRuleException("O arquivo de backup está corrompido.");
        }
    }
}
