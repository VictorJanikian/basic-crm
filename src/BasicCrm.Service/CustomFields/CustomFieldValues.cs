using System.Globalization;
using System.Text.Json;
using BasicCrm.Entities;
using BasicCrm.Service.Common;

namespace BasicCrm.Service.CustomFields;

/// <summary>
/// Valida e normaliza os valores enviados para os campos personalizados de um contato.
/// Valores vazios são descartados, para o JSON guardar só o que foi preenchido.
/// </summary>
public static class CustomFieldValues
{
    public static Dictionary<string, JsonElement> Normalize(
        IReadOnlyDictionary<string, JsonElement>? values,
        IReadOnlyList<CustomFieldDefinition> definitions)
    {
        values ??= new Dictionary<string, JsonElement>();

        var unknownKey = values.Keys.FirstOrDefault(key => definitions.All(d => d.Key != key));
        if (unknownKey is not null)
            throw new BusinessRuleException($"O campo \"{unknownKey}\" não existe neste projeto.");

        var normalized = new Dictionary<string, JsonElement>();
        foreach (var definition in definitions)
        {
            var value = values.TryGetValue(definition.Key, out var raw) && !IsEmpty(raw)
                ? NormalizeValue(definition, raw)
                : (JsonElement?)null;

            if (value is null)
            {
                if (definition.Required)
                    throw new BusinessRuleException($"O campo \"{definition.Label}\" é obrigatório.");
                continue;
            }

            normalized[definition.Key] = value.Value;
        }

        return normalized;
    }

    private static bool IsEmpty(JsonElement value) =>
        value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
        || (value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.GetString()));

    private static JsonElement NormalizeValue(CustomFieldDefinition definition, JsonElement value) => definition.Type switch
    {
        CustomFieldType.Text => JsonSerializer.SerializeToElement(ReadText(definition, value)),
        CustomFieldType.Number => JsonSerializer.SerializeToElement(ReadNumber(definition, value)),
        CustomFieldType.Date => JsonSerializer.SerializeToElement(ReadDate(definition, value)),
        CustomFieldType.Select => JsonSerializer.SerializeToElement(ReadOption(definition, value)),
        CustomFieldType.Bool => JsonSerializer.SerializeToElement(ReadBool(definition, value)),
        CustomFieldType.Url => JsonSerializer.SerializeToElement(ReadUrl(definition, value)),
        _ => throw new BusinessRuleException($"Tipo de campo não suportado: {definition.Type}."),
    };

    private static string ReadText(CustomFieldDefinition definition, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
            throw Invalid(definition, "um texto");
        return value.GetString()!.Trim();
    }

    private static decimal ReadNumber(CustomFieldDefinition definition, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
            return number;
        if (value.ValueKind == JsonValueKind.String
            && decimal.TryParse(value.GetString()!.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out number))
            return number;
        throw Invalid(definition, "um número");
    }

    private static string ReadDate(CustomFieldDefinition definition, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String
            && DateOnly.TryParseExact(value.GetString()!.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        throw Invalid(definition, "uma data (AAAA-MM-DD)");
    }

    private static string ReadOption(CustomFieldDefinition definition, JsonElement value)
    {
        var text = ReadText(definition, value);
        return definition.Options.FirstOrDefault(option => string.Equals(option, text, StringComparison.CurrentCultureIgnoreCase))
            ?? throw new BusinessRuleException($"\"{text}\" não é uma opção válida para o campo \"{definition.Label}\".");
    }

    private static bool ReadBool(CustomFieldDefinition definition, JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw Invalid(definition, "sim ou não"),
    };

    private static string ReadUrl(CustomFieldDefinition definition, JsonElement value)
    {
        var text = ReadText(definition, value);
        var withScheme = text.Contains("://") ? text : $"https://{text}";
        if (Uri.TryCreate(withScheme, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && uri.Host.Contains('.'))
            return uri.ToString();
        throw Invalid(definition, "um link válido");
    }

    private static BusinessRuleException Invalid(CustomFieldDefinition definition, string expected) =>
        new($"O campo \"{definition.Label}\" precisa ser {expected}.");
}
