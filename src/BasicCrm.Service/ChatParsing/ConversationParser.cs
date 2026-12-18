using System.Text.RegularExpressions;
using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing.Formats;

namespace BasicCrm.Service.ChatParsing;

public static class ConversationParser
{
    // Os padrões são editáveis pelo usuário; o limite impede que um regex ruim trave o servidor.
    private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

    public static ParsedConversation Parse(
        string rawText,
        IEnumerable<ParserProfile> profiles,
        IReadOnlyCollection<string> myNames,
        DateTime localNow)
    {
        var lines = ConversationText.ToLines(rawText);

        var best = profiles
            .Where(profile => profile.Enabled)
            .OrderBy(profile => profile.Priority)
            .Select(profile => new Candidate(profile, Read(profile, lines, localNow)))
            .Where(candidate => candidate.Reading.RecognizedLines > 0)
            .MaxBy(candidate => candidate.Reading.RecognizedLines);

        var messages = (best?.Reading ?? GenericFormat.Read(lines)).Messages;
        var senders = SenderResolver.Resolve(messages, myNames);

        return new ParsedConversation(
            best?.Profile.Format ?? ConversationFormat.Generic,
            best?.Profile.Name,
            messages.Select(m => new ParsedMessage(senders.SideOf(m.SenderName), m.SenderName, m.SentAt, m.Text)).ToList(),
            senders.Names,
            senders.Warnings);
    }

    private static FormatReading Read(ParserProfile profile, string[] lines, DateTime localNow)
    {
        var pattern = new Regex(profile.Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, PatternTimeout);
        var dateFormats = (profile.DateFormat ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return profile.Format switch
        {
            ConversationFormat.WhatsApp => WhatsAppFormat.Read(lines, pattern, dateFormats),
            ConversationFormat.InstagramWeb => InstagramWebFormat.Read(lines, pattern, dateFormats, localNow),
            _ => GenericFormat.Read(lines),
        };
    }

    private sealed record Candidate(ParserProfile Profile, FormatReading Reading);
}
