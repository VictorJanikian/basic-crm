using System.Text.RegularExpressions;
using BasicCrm.Service.Common;

namespace BasicCrm.Service.Agents;

/// <summary>
/// Campos que o usuário preenche na hora de rodar um agente, escritos na tarefa como <c>{{cidade}}</c>.
/// O mesmo campo pode aparecer várias vezes; maiúsculas e espaços em volta do nome não fazem diferença.
/// </summary>
public static partial class PromptFields
{
    public const int ValueMaxLength = 500;

    [GeneratedRegex(@"\{\{\s*([^{}]+?)\s*\}\}")]
    private static partial Regex FieldPattern();

    public static IReadOnlyList<string> Extract(string prompt) =>
        FieldPattern().Matches(prompt)
            .Select(match => match.Groups[1].Value)
            .DistinctBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static string Fill(string prompt, IReadOnlyDictionary<string, string>? inputs)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in inputs ?? new Dictionary<string, string>())
            values[name.Trim()] = value.Trim();

        var missing = Extract(prompt).Where(field => string.IsNullOrEmpty(values.GetValueOrDefault(field))).ToList();
        if (missing.Count > 0)
            throw new BusinessRuleException($"Preencha: {string.Join(", ", missing)}.");
        if (values.Values.Any(value => value.Length > ValueMaxLength))
            throw new BusinessRuleException($"Cada campo deve ter no máximo {ValueMaxLength} caracteres.");

        return FieldPattern().Replace(prompt, match => values[match.Groups[1].Value]);
    }
}
