using System.Text.Json;
using System.Text.Json.Serialization;

namespace BasicCrm.Host.Assistant;

public record AssistantMessageRequest(string Text, int? ProjectId = null, int? ContactId = null);

public record AssistantStateDto(bool Available, string? UnavailableReason, bool Busy, IReadOnlyList<AssistantEntry> Transcript);

public static class AssistantEventType
{
    public const string Text = "text";
    public const string Tool = "tool";
    public const string ToolResult = "toolResult";
    public const string Done = "done";
}

public record AssistantEvent(string Type)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ToolId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ToolName { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public JsonElement? ToolInput { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? IsError { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Error { get; init; }

    public static AssistantEvent TextDelta(string text) => new(AssistantEventType.Text) { Text = text };
    public static AssistantEvent ToolCall(string id, string name, JsonElement input) =>
        new(AssistantEventType.Tool) { ToolId = id, ToolName = name, ToolInput = input };
    public static AssistantEvent ToolFinished(string id, bool isError) => new(AssistantEventType.ToolResult) { ToolId = id, IsError = isError };
    public static AssistantEvent Done(string? error = null) => new(AssistantEventType.Done) { Error = error };
}

public static class AssistantEntryKind
{
    public const string User = "user";
    public const string Assistant = "assistant";
    public const string Tool = "tool";
    public const string Error = "error";
}

public static class ToolStatus
{
    public const string Running = "running";
    public const string Ok = "ok";
    public const string Failed = "error";
}

public record AssistantEntry(string Kind)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ToolId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ToolName { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public JsonElement? ToolInput { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Status { get; init; }
}
