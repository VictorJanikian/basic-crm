namespace BasicCrm.Host.Assistant;

public static class ClaudeCli
{
    private static readonly string[] ExecutableNames = ["claude.exe", "claude.cmd"];

    public static string? Locate(AssistantOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ClaudePath))
            return File.Exists(options.ClaudePath) ? options.ClaudePath : null;

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var candidateFolders = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Append(Path.Combine(userProfile, ".local", "bin"))
            .Append(Path.Combine(appData, "npm"));

        return candidateFolders
            .SelectMany(folder => ExecutableNames.Select(name => Path.Combine(folder, name)))
            .FirstOrDefault(File.Exists);
    }
}
