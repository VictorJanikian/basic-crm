namespace BasicCrm.Service.ChatParsing.Formats;

internal sealed record RawMessage(string? SenderName, DateTime? SentAt, string Text);

internal sealed record FormatReading(IReadOnlyList<RawMessage> Messages, int RecognizedLines);
