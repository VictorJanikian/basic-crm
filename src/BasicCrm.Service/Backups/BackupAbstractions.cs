namespace BasicCrm.Service.Backups;

public enum BackupLocation
{
    Local,
    GoogleDrive,
}

public enum BackupTrigger
{
    Manual,
    Automatic,
    BeforeRestore,
}

public record StoredBackup(string Id, string FileName, DateTime CreatedAt, long SizeBytes);

/// <summary><see cref="Detail"/> é o que identifica o destino para o usuário: a pasta local ou a conta do Google.</summary>
public record BackupDestinationInfo(bool Available, string? Detail, string? Problem = null);

public interface IBackupDestination
{
    BackupLocation Location { get; }
    Task<BackupDestinationInfo> DescribeAsync(CancellationToken cancellationToken);
    Task UploadAsync(string filePath, string fileName, CancellationToken cancellationToken);
    Task<IReadOnlyList<StoredBackup>> ListAsync(CancellationToken cancellationToken);
    Task DownloadAsync(string backupId, string destinationFile, CancellationToken cancellationToken);
    Task DeleteAsync(string backupId, CancellationToken cancellationToken);
}

public interface IDatabaseSnapshot
{
    /// <summary>Copia o banco inteiro, de forma consistente, mesmo com o sistema em uso.</summary>
    Task CreateAsync(string destinationFile, CancellationToken cancellationToken);

    /// <summary>Valida o arquivo e substitui todos os dados atuais pelos dele.</summary>
    Task RestoreAsync(string sourceFile, CancellationToken cancellationToken);
}

public record GoogleDriveStatusDto(bool ClientConfigured, bool Connected, string? AccountEmail, string? Problem);

public interface IGoogleDriveAccount
{
    Task<GoogleDriveStatusDto> GetStatusAsync(CancellationToken cancellationToken);
    Task SaveClientSecretsAsync(string clientSecretsJson, CancellationToken cancellationToken);
    Task RemoveClientSecretsAsync(CancellationToken cancellationToken);
    Task<string> StartAuthorizationAsync(string redirectUri, CancellationToken cancellationToken);
    Task CompleteAuthorizationAsync(string state, string code, CancellationToken cancellationToken);
    Task DisconnectAsync(CancellationToken cancellationToken);
}
