using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Service.Interactions;

namespace BasicCrm.Service.Contacts;

public record ContactDto(
    int Id,
    int ProjectId,
    int StageId,
    string Name,
    string? Company,
    string? Phone,
    string? Email,
    string? Instagram,
    string? Source,
    string? Notes,
    IReadOnlyDictionary<string, JsonElement> CustomFields,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime StageChangedAt,
    int InteractionCount)
{
    public static ContactDto From(Contact contact, int interactionCount) => new(
        contact.Id, contact.ProjectId, contact.StageId, contact.Name, contact.Company, contact.Phone,
        contact.Email, contact.Instagram, contact.Source, contact.Notes, contact.CustomFields,
        contact.CreatedAt, contact.UpdatedAt, contact.StageChangedAt, interactionCount);
}

public record ContactInput(
    string Name,
    string? Company = null,
    string? Phone = null,
    string? Email = null,
    string? Instagram = null,
    string? Source = null,
    string? Notes = null,
    IReadOnlyDictionary<string, JsonElement>? CustomFields = null);

public record CreateContactRequest(
    string Name,
    string? Company = null,
    string? Phone = null,
    string? Email = null,
    string? Instagram = null,
    string? Source = null,
    string? Notes = null,
    IReadOnlyDictionary<string, JsonElement>? CustomFields = null,
    int? StageId = null)
{
    public ContactInput ToInput() => new(Name, Company, Phone, Email, Instagram, Source, Notes, CustomFields);
}

public record MoveContactStageRequest(int StageId, CreateInteractionRequest? Interaction = null);
