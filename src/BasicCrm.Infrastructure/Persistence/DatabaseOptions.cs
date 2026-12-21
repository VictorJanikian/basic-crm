namespace BasicCrm.Infrastructure.Persistence;

public class DatabaseOptions
{
    public const string SectionName = "Database";

    public string Path { get; set; } = DefaultPath;

    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BasicCrm",
        "crm.db");

    public string ConnectionString => $"Data Source={Path}";

    /// <summary>Pasta do banco, onde também ficam os backups locais e a conexão com o Google.</summary>
    public string DataDirectory => System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!;
}
