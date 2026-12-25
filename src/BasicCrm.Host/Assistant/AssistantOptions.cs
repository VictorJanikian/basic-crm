namespace BasicCrm.Host.Assistant;

public class AssistantOptions
{
    public const string SectionName = "Assistant";

    /// <summary>Caminho do executável do Claude Code. Vazio: procura no PATH e nos locais de instalação padrão.</summary>
    public string? ClaudePath { get; set; }

    /// <summary>Modelo do Claude (ex.: opus, sonnet). Vazio: o padrão da conta.</summary>
    public string? Model { get; set; }

    /// <summary>Versão fixa, para que uma atualização do pacote não mude o comportamento sem aviso.</summary>
    public string ChromeDevToolsPackage { get; set; } = "chrome-devtools-mcp@1.17.0";
}
