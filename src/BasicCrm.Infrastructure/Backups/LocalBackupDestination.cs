using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;

namespace BasicCrm.Infrastructure.Backups;

public class LocalBackupDestination(DatabaseOptions options) : IBackupDestination
{
    public string Folder { get; } = Path.Combine(options.DataDirectory, "backups");

    public BackupLocation Location => BackupLocation.Local;

    public Task<BackupDestinationInfo> DescribeAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new BackupDestinationInfo(Available: true, Detail: Folder));

    public async Task UploadAsync(string filePath, string fileName, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Folder);
        await using var source = File.OpenRead(filePath);
        await using var destination = new FileStream(PathOf(fileName), FileMode.Create);
        await source.CopyToAsync(destination, cancellationToken);
    }

    public Task<IReadOnlyList<StoredBackup>> ListAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(Folder)) return Task.FromResult<IReadOnlyList<StoredBackup>>([]);

        IReadOnlyList<StoredBackup> backups = new DirectoryInfo(Folder)
            .EnumerateFiles($"{BackupService.FilePrefix}*.zip")
            .Select(file => new StoredBackup(file.Name, file.Name, file.LastWriteTimeUtc, file.Length))
            .ToList();
        return Task.FromResult(backups);
    }

    public Task DownloadAsync(string backupId, string destinationFile, CancellationToken cancellationToken)
    {
        File.Copy(PathOf(backupId), destinationFile);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string backupId, CancellationToken cancellationToken)
    {
        File.Delete(PathOf(backupId));
        return Task.CompletedTask;
    }

    private string PathOf(string fileName)
    {
        if (Path.GetFileName(fileName) != fileName || !fileName.StartsWith(BackupService.FilePrefix, StringComparison.Ordinal))
            throw new NotFoundException("Backup não encontrado.");
        return Path.Combine(Folder, fileName);
    }
}
