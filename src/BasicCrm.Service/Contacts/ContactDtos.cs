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

public record ContactSearchRequest(string? Query = null, int? ProjectId = null, int? StageId = null, int Limit = 20);

public record ContactSearchResultDto(ContactDto Contact, string ProjectName, string StageName);

/// <summary>
/// Alteração parcial: <c>null</c> mantém o valor atual e texto vazio apaga.
/// Nos campos personalizados, só as chaves enviadas mudam; um valor nulo apaga o campo.
/// </summary>
public record ContactPatch(
    string? Name = null,
    string? Company = null,
    string? Phone = null,
    string? Email = null,
    string? Instagram = null,
    string? Source = null,
    string? Notes = null,
    IReadOnlyDictionary<string, JsonElement>? CustomFields = null);
