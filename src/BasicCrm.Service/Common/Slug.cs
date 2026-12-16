using System.Globalization;
using System.Text;

namespace BasicCrm.Service.Common;

public static class Slug
{
    public static string From(string text)
    {
        var builder = new StringBuilder();
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsAsciiLetterOrDigit(character))
                builder.Append(char.ToLowerInvariant(character));
            else if (builder.Length > 0 && builder[^1] != '_')
                builder.Append('_');
        }

        var slug = builder.ToString().Trim('_');
        return slug.Length == 0 ? "campo" : slug;
    }
}
