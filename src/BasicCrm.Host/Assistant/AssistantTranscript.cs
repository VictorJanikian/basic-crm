namespace BasicCrm.Host.Assistant;

/// <summary>A conversa como a tela mostra. O front aplica os mesmos eventos do mesmo jeito enquanto recebe a resposta.</summary>
public sealed class AssistantTranscript
{
    private readonly List<AssistantEntry> entries = [];
    private readonly Lock sync = new();

    public IReadOnlyList<AssistantEntry> Snapshot()
    {
        lock (sync) return entries.ToList();
    }

    public void AddUserMessage(string text)
    {
        lock (sync) entries.Add(new AssistantEntry(AssistantEntryKind.User) { Text = text });
    }

    public void Apply(AssistantEvent @event)
    {
        lock (sync)
        {
            switch (@event.Type)
            {
                case AssistantEventType.Text:
                    if (entries.Count > 0 && entries[^1].Kind == AssistantEntryKind.Assistant)
                        entries[^1] = entries[^1] with { Text = entries[^1].Text + @event.Text };
                    else
                        entries.Add(new AssistantEntry(AssistantEntryKind.Assistant) { Text = @event.Text });
                    break;

                case AssistantEventType.Tool:
                    entries.Add(new AssistantEntry(AssistantEntryKind.Tool)
                    {
                        ToolId = @event.ToolId,
                        ToolName = @event.ToolName,
                        ToolInput = @event.ToolInput,
                        Status = ToolStatus.Running,
                    });
                    break;

                case AssistantEventType.ToolResult:
                    var index = entries.FindLastIndex(entry => entry.ToolId == @event.ToolId);
                    if (index >= 0)
                        entries[index] = entries[index] with { Status = @event.IsError == true ? ToolStatus.Failed : ToolStatus.Ok };
                    break;

                case AssistantEventType.Done when @event.Error is not null:
                    entries.Add(new AssistantEntry(AssistantEntryKind.Error) { Text = @event.Error });
                    break;
            }
        }
    }

    public void Clear()
    {
        lock (sync) entries.Clear();
    }
}
