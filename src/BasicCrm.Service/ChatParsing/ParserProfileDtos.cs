using BasicCrm.Entities;

namespace BasicCrm.Service.ChatParsing;

public record ParserProfileDto(
    int Id,
    string Name,
    ConversationFormat Format,
    string Pattern,
    string? DateFormat,
    int Priority,
    bool Enabled,
    bool IsDefault,
    bool DiffersFromDefault)
{
    public static ParserProfileDto From(ParserProfile profile)
    {
        var original = DefaultParserProfiles.Find(profile.DefaultKey);
        var differsFromDefault = original is not null && (
            original.Name != profile.Name ||
            original.Format != profile.Format ||
            original.Pattern != profile.Pattern ||
            original.DateFormat != profile.DateFormat);

        return new ParserProfileDto(
            profile.Id, profile.Name, profile.Format, profile.Pattern, profile.DateFormat,
            profile.Priority, profile.Enabled, original is not null, differsFromDefault);
    }
}

public record ParserProfileInput(string Name, ConversationFormat Format, string Pattern, string? DateFormat, bool Enabled = true);

public record ReorderParserProfilesRequest(IReadOnlyList<int> ProfileIds);

public record TestParserProfileRequest(ConversationFormat Format, string Pattern, string? DateFormat, string Text);

public record ParserProfileTestDto(
    int RecognizedLines,
    int TotalLines,
    IReadOnlyList<ParsedMessage> Messages,
    IReadOnlyList<string> SenderNames,
    IReadOnlyList<string> Warnings);
