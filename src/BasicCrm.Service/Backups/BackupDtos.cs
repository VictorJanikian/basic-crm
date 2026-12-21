namespace BasicCrm.Service.Backups;

public record BackupSettingsDto(bool AutoEnabled, int IntervalHours, int KeepLast)
{
    public static BackupSettingsDto Default { get; } = new(AutoEnabled: true, IntervalHours: 24, KeepLast: 15);
}

public record DestinationResultDto(BackupLocation Location, bool Succeeded, string? Error);

public record BackupRunDto(
    DateTime At,
    BackupTrigger Trigger,
    string? FileName,
    string? Error,
    IReadOnlyList<DestinationResultDto> Results)
{
    public bool Succeeded => Error is null && Results.Count > 0 && Results.All(result => result.Succeeded);
    public bool SavedSomewhere => Error is null && Results.Any(result => result.Succeeded);
}

public record DestinationDto(BackupLocation Location, bool Available, string? Detail, string? Problem);

public record BackupOverviewDto(
    BackupSettingsDto Settings,
    BackupRunDto? LastRun,
    DateTime? NextAutomaticRunAt,
    IReadOnlyList<DestinationDto> Destinations);

public record BackupFileDto(BackupLocation Location, string Id, string FileName, DateTime CreatedAt, long SizeBytes);

public record DestinationErrorDto(BackupLocation Location, string Error);

public record BackupListDto(IReadOnlyList<BackupFileDto> Files, IReadOnlyList<DestinationErrorDto> Errors);

public record RestoreBackupRequest(BackupLocation Location, string Id);

public record RestoreResultDto(string RestoredFileName, string? SafetyBackupFileName);
