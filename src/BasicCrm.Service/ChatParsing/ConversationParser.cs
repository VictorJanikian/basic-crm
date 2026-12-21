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
        var warnings = new List<string>();
        Candidate? best = null;

        foreach (var profile in profiles.Where(profile => profile.Enabled).OrderBy(profile => profile.Priority))
        {
            FormatReading reading;
            try
            {
                reading = Read(profile, lines, localNow);
            }
            catch (Exception exception) when (exception is RegexMatchTimeoutException or ArgumentException)
            {
                warnings.Add($"O formato “{profile.Name}” não conseguiu analisar o texto e foi ignorado.");
                continue;
            }

            if (reading.RecognizedLines > (best?.Reading.RecognizedLines ?? 0)) best = new Candidate(profile, reading);
        }

        var conversation = ToConversation(best?.Reading ?? GenericFormat.Read(lines), myNames, warnings);
        return best is null
            ? conversation
            : conversation with { Format = best.Profile.Format, ProfileName = best.Profile.Name };
    }

    /// <summary>Lê o texto só com o formato indicado, mesmo que ele não reconheça nada.</summary>
    /// <exception cref="RegexMatchTimeoutException">O padrão demorou demais em alguma linha.</exception>
    public static ProfileTestResult Test(string rawText, ParserProfile profile, IReadOnlyCollection<string> myNames, DateTime localNow)
    {
        var lines = ConversationText.ToLines(rawText);
        var reading = Read(profile, lines, localNow);
        var conversation = ToConversation(reading, myNames, []) with { Format = profile.Format, ProfileName = profile.Name };
        return new ProfileTestResult(reading.RecognizedLines, lines.Count(line => line.Trim().Length > 0), conversation);
    }

    public static Regex CreatePattern(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, PatternTimeout);

    public static string[] SplitDateFormats(string? dateFormats) =>
        (dateFormats ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static ParsedConversation ToConversation(FormatReading reading, IReadOnlyCollection<string> myNames, List<string> warnings)
    {
        var senders = SenderResolver.Resolve(reading.Messages, myNames);
        return new ParsedConversation(
            ConversationFormat.Generic,
            null,
            reading.Messages.Select(m => new ParsedMessage(senders.SideOf(m.SenderName), m.SenderName, m.SentAt, m.Text)).ToList(),
            senders.Names,
            [.. warnings, .. senders.Warnings]);
    }

    private static FormatReading Read(ParserProfile profile, string[] lines, DateTime localNow)
    {
        var pattern = CreatePattern(profile.Pattern);
        var dateFormats = SplitDateFormats(profile.DateFormat);

        return profile.Format switch
        {
            ConversationFormat.WhatsApp => WhatsAppFormat.Read(lines, pattern, dateFormats),
            ConversationFormat.InstagramWeb => InstagramWebFormat.Read(lines, pattern, dateFormats, localNow),
            _ => GenericFormat.Read(lines),
        };
    }

    private sealed record Candidate(ParserProfile Profile, FormatReading Reading);
}

public record ProfileTestResult(int RecognizedLines, int TotalLines, ParsedConversation Conversation);
