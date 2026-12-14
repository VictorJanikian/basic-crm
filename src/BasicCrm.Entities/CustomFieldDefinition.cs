namespace BasicCrm.Entities;

public class CustomFieldDefinition
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public required string Key { get; set; }
    public required string Label { get; set; }
    public CustomFieldType Type { get; set; }
    public List<string> Options { get; set; } = [];
    public int Order { get; set; }
    public bool Required { get; set; }

    public Project? Project { get; set; }
}
