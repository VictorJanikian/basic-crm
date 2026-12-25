using Microsoft.Extensions.FileProviders;

namespace BasicCrm.Host.Desktop;

/// <summary>Arquivos que vão dentro do executável: as configurações padrão, o ícone e, no build de release, o front.</summary>
public static class EmbeddedAssets
{
    private const string SettingsFile = "appsettings.json";
    private const string IconFile = "basic-crm.ico";
    private const string WebRootFolder = "wwwroot";

    private static readonly ManifestEmbeddedFileProvider Files = new(typeof(EmbeddedAssets).Assembly);

    /// <summary>Entra antes das demais fontes, para que um appsettings.json ao lado do executável ainda possa sobrescrever.</summary>
    public static void AddEmbeddedDefaults(this ConfigurationManager configuration)
    {
        var source = new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource
        {
            FileProvider = Files,
            Path = SettingsFile,
            Optional = false,
        };
        configuration.Sources.Insert(0, source);
    }

    public static void UseEmbeddedWebRootWhenMissing(this IWebHostEnvironment environment)
    {
        if (Directory.Exists(environment.WebRootPath)) return;
        if (!Files.GetDirectoryContents(WebRootFolder).Exists) return;

        environment.WebRootFileProvider = new ManifestEmbeddedFileProvider(typeof(EmbeddedAssets).Assembly, WebRootFolder);
    }

    public static Stream OpenIcon() => Files.GetFileInfo(IconFile).CreateReadStream();
}
