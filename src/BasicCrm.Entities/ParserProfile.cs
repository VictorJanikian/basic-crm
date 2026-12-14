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
}
