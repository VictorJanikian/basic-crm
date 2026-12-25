using System.Text.Json;

namespace BasicCrm.Host.Assistant;

/// <summary>
/// Traduz as linhas que o Claude Code escreve com <c>--output-format stream-json</c> nos eventos que a tela entende.
/// O texto chega aos pedaços (<c>stream_event</c>), as chamadas de ferramenta chegam completas na mensagem do
/// assistente e os resultados delas voltam numa mensagem de usuário; <c>result</c> fecha a vez.
/// </summary>
public static class ClaudeOutputParser
{
    private const string InterruptedResultSubtype = "error_during_execution";

    public static IEnumerable<AssistantEvent> Parse(string line)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(line);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            yield break;
        }

        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var type)) yield break;
        // Mensagens de subagentes não fazem parte da conversa mostrada (o assistente nem tem a ferramenta de subagentes).
        if (root.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind == JsonValueKind.String) yield break;

        switch (type.GetString())
        {
            case "stream_event":
                if (TextDelta(root) is { } delta) yield return AssistantEvent.TextDelta(delta);
                break;

            case "assistant":
                foreach (var block in ContentBlocks(root).Where(block => Is(block, "tool_use")))
                    yield return AssistantEvent.ToolCall(
                        block.GetProperty("id").GetString()!, block.GetProperty("name").GetString()!, block.GetProperty("input"));
                break;

            case "user":
                foreach (var block in ContentBlocks(root).Where(block => Is(block, "tool_result")))
                    yield return AssistantEvent.ToolFinished(
                        block.GetProperty("tool_use_id").GetString()!,
                        block.TryGetProperty("is_error", out var isError) && isError.ValueKind == JsonValueKind.True);
                break;

            case "result":
                yield return AssistantEvent.Done(ResultError(root));
                break;
        }
    }

    private static string? TextDelta(JsonElement root)
    {
        if (!root.TryGetProperty("event", out var streamEvent) || !Is(streamEvent, "content_block_delta")) return null;
        if (!streamEvent.TryGetProperty("delta", out var delta) || !Is(delta, "text_delta")) return null;
        return delta.GetProperty("text").GetString();
    }

    private static string? ResultError(JsonElement root)
    {
        var isError = root.TryGetProperty("is_error", out var flag) && flag.ValueKind == JsonValueKind.True;
        var subtype = root.TryGetProperty("subtype", out var subtypeElement) ? subtypeElement.GetString() : null;
        if (!isError && subtype == "success") return null;
        if (subtype == InterruptedResultSubtype) return null;

        var detail = root.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.String ? result.GetString() : null;
        return string.IsNullOrWhiteSpace(detail) ? "O assistente não conseguiu terminar a resposta." : detail;
    }

    private static IEnumerable<JsonElement> ContentBlocks(JsonElement root) =>
        root.TryGetProperty("message", out var message)
        && message.TryGetProperty("content", out var content)
        && content.ValueKind == JsonValueKind.Array
            ? content.EnumerateArray()
            : [];

    private static bool Is(JsonElement element, string type) =>
        element.TryGetProperty("type", out var value) && value.GetString() == type;
}
