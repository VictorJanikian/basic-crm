using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.CustomFields;

public class CustomFieldService(ICrmDbContext db)
{
    public const int LabelMaxLength = 120;
    public const int OptionMaxLength = 80;

    public async Task<IReadOnlyList<CustomFieldDto>> ListAsync(int projectId, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var fields = await LoadOrderedAsync(projectId, cancellationToken);
        return fields.Select(CustomFieldDto.From).ToList();
    }

    public async Task<CustomFieldDto> CreateAsync(int projectId, CreateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var fields = await LoadOrderedAsync(projectId, cancellationToken);
        var label = RequiredText.Normalize(request.Label, "Nome do campo", LabelMaxLength);
        EnsureUniqueLabel(fields, label, ignoredFieldId: null);

        var field = new CustomFieldDefinition
        {
            ProjectId = projectId,
            Key = UniqueKey(fields, Slug.From(label)),
            Label = label,
            Type = request.Type,
            Options = NormalizeOptions(request.Type, request.Options),
            Order = fields.Count + 1,
            Required = request.Required,
        };

        db.CustomFieldDefinitions.Add(field);
        await db.SaveChangesAsync(cancellationToken);
        return CustomFieldDto.From(field);
    }

    /// <summary>
    /// O tipo não pode ser trocado depois de criado: os valores já gravados nos contatos
    /// deixariam de ser válidos. Para mudar o tipo, cria-se outro campo.
    /// </summary>
    public async Task<CustomFieldDto> UpdateAsync(int projectId, int fieldId, UpdateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        var fields = await LoadOrderedAsync(projectId, cancellationToken);
        var field = fields.SingleOrDefault(f => f.Id == fieldId)
            ?? throw new NotFoundException("Campo não encontrado.");

        var label = RequiredText.Normalize(request.Label, "Nome do campo", LabelMaxLength);
        EnsureUniqueLabel(fields, label, ignoredFieldId: fieldId);

        field.Label = label;
        field.Options = NormalizeOptions(field.Type, request.Options);
        field.Required = request.Required;

        await db.SaveChangesAsync(cancellationToken);
        return CustomFieldDto.From(field);
    }

    public async Task DeleteAsync(int projectId, int fieldId, CancellationToken cancellationToken = default)
    {
        var fields = await LoadOrderedAsync(projectId, cancellationToken);
        var field = fields.SingleOrDefault(f => f.Id == fieldId)
            ?? throw new NotFoundException("Campo não encontrado.");

        var contactsWithValue = await db.Contacts
            .Where(c => c.ProjectId == projectId)
            .ToListAsync(cancellationToken);
        foreach (var contact in contactsWithValue)
            contact.CustomFields.Remove(field.Key);

        fields.Remove(field);
        for (var index = 0; index < fields.Count; index++)
            fields[index].Order = index + 1;

        db.CustomFieldDefinitions.Remove(field);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureProjectExistsAsync(int projectId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
            throw new NotFoundException("Projeto não encontrado.");
    }

    private Task<List<CustomFieldDefinition>> LoadOrderedAsync(int projectId, CancellationToken cancellationToken) =>
        db.CustomFieldDefinitions
            .Where(f => f.ProjectId == projectId)
            .OrderBy(f => f.Order)
            .ToListAsync(cancellationToken);

    private static void EnsureUniqueLabel(IEnumerable<CustomFieldDefinition> fields, string label, int? ignoredFieldId)
    {
        if (fields.Any(f => f.Id != ignoredFieldId && string.Equals(f.Label, label, StringComparison.CurrentCultureIgnoreCase)))
            throw new BusinessRuleException($"Já existe um campo chamado \"{label}\" neste projeto.");
    }

    private static string UniqueKey(IEnumerable<CustomFieldDefinition> fields, string baseKey)
    {
        var usedKeys = fields.Select(f => f.Key).ToHashSet();
        var key = baseKey;
        for (var suffix = 2; usedKeys.Contains(key); suffix++)
            key = $"{baseKey}_{suffix}";
        return key;
    }

    private static List<string> NormalizeOptions(CustomFieldType type, IReadOnlyList<string>? options)
    {
        if (type != CustomFieldType.Select)
            return [];

        var normalized = (options ?? [])
            .Select(option => option.Trim())
            .Where(option => option.Length > 0)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        if (normalized.Count == 0)
            throw new BusinessRuleException("Um campo de seleção precisa de pelo menos uma opção.");
        if (normalized.Any(option => option.Length > OptionMaxLength))
            throw new BusinessRuleException($"Cada opção deve ter no máximo {OptionMaxLength} caracteres.");

        return normalized;
    }
}
