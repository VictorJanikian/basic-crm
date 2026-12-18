using System.Text;
using System.Text.RegularExpressions;

namespace BasicCrm.Service.ChatParsing;

internal static partial class ConversationText
{
    /// <summary>
    /// O WhatsApp insere marcas de direção e espaços especiais no texto copiado.
    /// O U+200D fica de fora porque é ele que une emojis compostos.
    /// </summary>
    public static string[] ToLines(string rawText)
    {
        var visible = InvisibleCharacters().Replace(rawText, "");
        var normalized = SpecialSpaces().Replace(visible, " ").Normalize(NormalizationForm.FormC);
        return normalized.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd()).ToArray();
    }

    [GeneratedRegex(@"[\u200B\u200E\u200F\u202A-\u202E\u2060\u2066-\u2069\uFEFF]")]
    private static partial Regex InvisibleCharacters();

    [GeneratedRegex(@"[\u00A0\u2009\u202F]")]
    private static partial Regex SpecialSpaces();
}
