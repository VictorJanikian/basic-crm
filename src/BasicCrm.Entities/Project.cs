namespace BasicCrm.Entities;

public class Project
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Color { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ArchivedAt { get; set; }

    public List<PipelineStage> Stages { get; set; } = [];
    public List<CustomFieldDefinition> CustomFields { get; set; } = [];
    public List<Contact> Contacts { get; set; } = [];
}
