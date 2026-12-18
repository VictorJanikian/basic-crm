using System.Text.RegularExpressions;

namespace BasicCrm.Service.ChatParsing.Formats;

internal static class WhatsAppFormat
{
    public static FormatReading Read(string[] lines, Regex headerPattern, string[] dateFormats)
    {
        var blocks = new List<Block> { new(null) };
        foreach (var line in lines)
        {
            var header = headerPattern.Match(line);
            if (header.Success) blocks.Add(new Block(header));
            else blocks[^1].Lines.Add(line);
        }

        var headers = blocks.Select(block => block.Header).OfType<Match>().ToList();
        if (headers.Count == 0) return new FormatReading([], 0);

        var dateFormat = ChooseDateFormat(headers, dateFormats);
        var messages = blocks
            .Where(block => !block.IsSystemNotice)
            .Select(block => block.ToMessage(dateFormat))
            .Where(message => message.Text.Length > 0)
            .ToList();

        // Linhas de continuação pertencem à mensagem acima, então também contam como reconhecidas.
        var recognizedLines = blocks.Skip(1).Sum(block => block.Lines.Count(line => line.Length > 0) + 1);
        return new FormatReading(messages, recognizedLines);
    }

    private static string? ChooseDateFormat(List<Match> headers, string[] dateFormats) =>
        dateFormats.FirstOrDefault(format =>
            headers.All(header => ChatDateTime.ParseDate(header.Groups["date"].Value, format) is not null));

    private sealed class Block(Match? header)
    {
        public Match? Header => header;
        public List<string> Lines { get; } = [];
        public bool IsSystemNotice => header is not null && !header.Groups["sender"].Success;

        public RawMessage ToMessage(string? dateFormat)
        {
            if (header is null) return new RawMessage(null, null, JoinText(Lines));

            return new RawMessage(
                header.Groups["sender"].Value.Trim(),
                ReadSentAt(header, dateFormat),
                JoinText(Lines.Prepend(header.Groups["text"].Value)));
        }

        private static string JoinText(IEnumerable<string> lines) => string.Join('\n', lines).Trim();

        private static DateTime? ReadSentAt(Match header, string? dateFormat)
        {
            if (dateFormat is null) return null;
            return ChatDateTime.ParseDate(header.Groups["date"].Value, dateFormat) + ChatDateTime.ParseTime(header.Groups["time"].Value);
        }
    }
}
