namespace BasicCrm.Service.Common;

public static class OptionalText
{
    public static string? Normalize(string? value, string fieldLabel, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length > maxLength)
            throw new BusinessRuleException($"{fieldLabel} deve ter no máximo {maxLength} caracteres.");
        return trimmed;
    }
}
