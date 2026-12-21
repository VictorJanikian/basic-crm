using BasicCrm.Service.Backups;
using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace BasicCrm.Infrastructure.Backups;

/// <summary>
/// Com o escopo drive.file o app só enxerga o que ele mesmo criou, então a pasta é achada pela marca
/// em appProperties, não pelo nome (o usuário pode renomeá-la ou movê-la no Drive à vontade).
/// </summary>
public class GoogleDriveBackupDestination(GoogleDriveAccount account) : IBackupDestination
{
    private const string FolderName = "Basic CRM - Backups";
    private const string FolderMimeType = "application/vnd.google-apps.folder";
    private const string MarkerKey = "basicCrm";
    private const string FolderMarker = "backups-folder";
    private const string BackupMarker = "backup";

    public BackupLocation Location => BackupLocation.GoogleDrive;

    public async Task<BackupDestinationInfo> DescribeAsync(CancellationToken cancellationToken)
    {
        var status = await account.GetStatusAsync(cancellationToken);
        return new BackupDestinationInfo(status.Connected, status.AccountEmail, status.Problem);
    }

    public async Task UploadAsync(string filePath, string fileName, CancellationToken cancellationToken)
    {
        using var drive = await account.CreateDriveServiceAsync(cancellationToken);
        var folderId = await FindOrCreateFolderAsync(drive, cancellationToken);

        var metadata = new DriveFile
        {
            Name = fileName,
            Parents = [folderId],
            AppProperties = new Dictionary<string, string> { [MarkerKey] = BackupMarker },
        };
        await using var content = File.OpenRead(filePath);
        var upload = drive.Files.Create(metadata, content, "application/zip");
        var progress = await upload.UploadAsync(cancellationToken);
        if (progress.Status != UploadStatus.Completed)
            throw progress.Exception ?? new InvalidOperationException("O envio para o Google Drive não terminou.");
    }

    public async Task<IReadOnlyList<StoredBackup>> ListAsync(CancellationToken cancellationToken)
    {
        using var drive = await account.CreateDriveServiceAsync(cancellationToken);
        var backups = new List<StoredBackup>();
        string? pageToken = null;
        do
        {
            var request = drive.Files.List();
            request.Q = $"appProperties has {{ key='{MarkerKey}' and value='{BackupMarker}' }} and trashed = false";
            request.Fields = "nextPageToken, files(id, name, size, createdTime)";
            request.PageSize = 200;
            request.PageToken = pageToken;

            var page = await request.ExecuteAsync(cancellationToken);
            backups.AddRange(page.Files.Select(file => new StoredBackup(
                file.Id, file.Name, file.CreatedTimeDateTimeOffset?.UtcDateTime ?? DateTime.MinValue, file.Size ?? 0)));
            pageToken = page.NextPageToken;
        } while (pageToken is not null);

        return backups;
    }

    public async Task DownloadAsync(string backupId, string destinationFile, CancellationToken cancellationToken)
    {
        using var drive = await account.CreateDriveServiceAsync(cancellationToken);
        await using var output = new FileStream(destinationFile, FileMode.CreateNew);
        var progress = await drive.Files.Get(backupId).DownloadAsync(output, cancellationToken);
        if (progress.Status != Google.Apis.Download.DownloadStatus.Completed)
            throw progress.Exception ?? new InvalidOperationException("O download do Google Drive não terminou.");
    }

    public async Task DeleteAsync(string backupId, CancellationToken cancellationToken)
    {
        using var drive = await account.CreateDriveServiceAsync(cancellationToken);
        await drive.Files.Delete(backupId).ExecuteAsync(cancellationToken);
    }

    private static async Task<string> FindOrCreateFolderAsync(DriveService drive, CancellationToken cancellationToken)
    {
        var search = drive.Files.List();
        search.Q = $"mimeType = '{FolderMimeType}' and appProperties has {{ key='{MarkerKey}' and value='{FolderMarker}' }} and trashed = false";
        search.Fields = "files(id)";
        var existing = (await search.ExecuteAsync(cancellationToken)).Files.FirstOrDefault();
        if (existing is not null) return existing.Id;

        var folder = new DriveFile
        {
            Name = FolderName,
            MimeType = FolderMimeType,
            AppProperties = new Dictionary<string, string> { [MarkerKey] = FolderMarker },
        };
        var create = drive.Files.Create(folder);
        create.Fields = "id";
        return (await create.ExecuteAsync(cancellationToken)).Id;
    }
}
