using System.Globalization;
using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing.Formats;
using BasicCrm.Service.Common;

namespace BasicCrm.Service.ChatParsing;

internal static class ParserProfileRules
{
    public const int MaxNameLength = 120;
    public const int MaxPatternLength = 4000;
    private const int MaxDateFormatLength = 60;

    private static readonly Dictionary<ConversationFormat, string[]> RequiredGroups = new()
    {
        [ConversationFormat.WhatsApp] = ["date", "time", "sender", "text"],
        [ConversationFormat.InstagramWeb] = ["time"],
    };

    public static ConversationFormat ValidateFormat(ConversationFormat format) =>
        RequiredGroups.ContainsKey(format)
            ? format
            : throw new BusinessRuleException("Escolha o tipo de conversa: WhatsApp ou Instagram Web.");

    public static string ValidatePattern(string? pattern, ConversationFormat format)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new BusinessRuleException("Padrão é obrigatório.");
        if (pattern.Length > MaxPatternLength)
            throw new BusinessRuleException($"Padrão deve ter no máximo {MaxPatternLength} caracteres.");

        string[] groupNames;
        try
        {
            groupNames = ConversationParser.CreatePattern(pattern).GetGroupNames();
        }
        catch (ArgumentException exception)
        {
            throw new BusinessRuleException($"O padrão não é uma expressão regular válida: {exception.Message}");
        }

        var missing = RequiredGroups[ValidateFormat(format)].Except(groupNames).ToList();
        if (missing.Count > 0)
            throw new BusinessRuleException($"O padrão precisa dos grupos {string.Join(", ", missing.Select(group => $"(?<{group}>…)"))}.");

        return pattern;
    }

    public static string? NormalizeDateFormats(string? value)
    {
        var formats = ConversationParser.SplitDateFormats(value);
        if (formats.Length == 0) return null;

        var invalid = formats.FirstOrDefault(format => !IsValidDateFormat(format));
        if (invalid is not null)
            throw new BusinessRuleException($"“{invalid}” não é um formato de data válido. Use d (dia), M (mês) e y (ano), como em d/M/yyyy.");

        var joined = string.Join(';', formats);
        if (joined.Length > MaxDateFormatLength)
            throw new BusinessRuleException($"Formatos de data devem ter no máximo {MaxDateFormatLength} caracteres.");
        return joined;
    }

    private static bool IsValidDateFormat(string format)
    {
        var hasAllParts = format.Contains('d') && format.Contains('M') && format.Contains('y');
        var hasOtherLetters = format.Any(c => char.IsLetter(c) && c is not ('d' or 'M' or 'y'));
        if (!hasAllParts || hasOtherLetters) return false;

        var sample = new DateTime(2024, 11, 23);
        return ChatDateTime.ParseDate(sample.ToString(format, CultureInfo.InvariantCulture), format) == sample;
    }
}
