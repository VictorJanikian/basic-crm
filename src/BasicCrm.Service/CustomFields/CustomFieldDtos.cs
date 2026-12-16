using BasicCrm.Entities;

namespace BasicCrm.Service.CustomFields;

public record CustomFieldDto(int Id, string Key, string Label, CustomFieldType Type, IReadOnlyList<string> Options, int Order, bool Required)
{
    public static CustomFieldDto From(CustomFieldDefinition field) =>
        new(field.Id, field.Key, field.Label, field.Type, field.Options, field.Order, field.Required);
}

public record CreateCustomFieldRequest(string Label, CustomFieldType Type, IReadOnlyList<string>? Options = null, bool Required = false);

public record UpdateCustomFieldRequest(string Label, IReadOnlyList<string>? Options, bool Required);
