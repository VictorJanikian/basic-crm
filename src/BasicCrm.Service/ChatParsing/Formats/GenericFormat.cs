namespace BasicCrm.Service.ChatParsing.Formats;

internal static class GenericFormat
{
    public static FormatReading Read(string[] lines) =>
        new(lines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => new RawMessage(null, null, line.Trim())).ToList(), 0);
}
