using System.Globalization;
using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing.Formats;

namespace BasicCrm.Service.ChatParsing;

internal sealed record ResolvedSenders(
    IReadOnlyList<string> Names,
    IReadOnlyDictionary<string, MessageSender> Sides,
    IReadOnlyList<string> Warnings)
{
    public MessageSender? SideOf(string? name) =>
        name is not null && Sides.TryGetValue(name, out var side) ? side : null;
}

internal static class SenderResolver
{
    public static ResolvedSenders Resolve(IEnumerable<RawMessage> messages, IReadOnlyCollection<string> myNames)
    {
        var names = messages.Select(m => m.SenderName).OfType<string>().Distinct().ToList();
        var mine = names.Where(name => myNames.Any(myName => IsSameName(name, myName))).ToHashSet();

        // Um único nome desconhecido é o contato; com mais de um, adivinhar poderia inverter a conversa.
        var canIdentify = mine.Count > 0 || (myNames.Count > 0 && names.Count == 1);
        var sides = canIdentify
            ? names.ToDictionary(name => name, name => mine.Contains(name) ? MessageSender.Me : MessageSender.Contact)
            : [];

        return new ResolvedSenders(names, sides, CreateWarnings(names, canIdentify));
    }

    private static List<string> CreateWarnings(List<string> names, bool canIdentify)
    {
        var warnings = new List<string>();
        if (names.Count > 0 && !canIdentify)
            warnings.Add($"Não identifiquei qual destes nomes é o seu: {string.Join(", ", names)}.");
        if (names.Count > 2)
            warnings.Add($"A conversa tem mais de duas pessoas: {string.Join(", ", names)}.");
        return warnings;
    }

    private static bool IsSameName(string first, string second) =>
        string.Compare(
            CollapseSpaces(first),
            CollapseSpaces(second),
            CultureInfo.InvariantCulture,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    private static string CollapseSpaces(string name) =>
        string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
