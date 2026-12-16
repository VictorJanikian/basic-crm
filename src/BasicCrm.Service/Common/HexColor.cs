using System.Text.RegularExpressions;

namespace BasicCrm.Service.Common;

public static partial class HexColor
{
    public static string Normalize(string color)
    {
        var trimmed = color.Trim();
        if (!HexColorPattern().IsMatch(trimmed))
            throw new BusinessRuleException($"Cor inválida: \"{color}\". Use o formato #RRGGBB.");

        return trimmed.ToLowerInvariant();
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorPattern();
}
