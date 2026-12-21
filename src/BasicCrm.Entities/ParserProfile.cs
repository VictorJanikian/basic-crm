namespace BasicCrm.Entities;

public class ParserProfile
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public ConversationFormat Format { get; set; }
    public required string Pattern { get; set; }
    public string? DateFormat { get; set; }
    public int Priority { get; set; }
    public bool Enabled { get; set; } = true;

    /// <summary>Identifica os formatos que vêm com o sistema, para poder restaurá-los; nulo nos criados pelo usuário.</summary>
    public string? DefaultKey { get; set; }
}
