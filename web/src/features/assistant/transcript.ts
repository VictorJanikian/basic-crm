import type { AssistantEntry, AssistantEvent } from './types'

/** Mesma regra do AssistantTranscript do servidor, para a conversa na tela bater com a guardada. */
export function applyEvent(entries: AssistantEntry[], event: AssistantEvent): AssistantEntry[] {
  switch (event.type) {
    case 'text': {
      const last = entries.at(-1)
      if (last?.kind === 'assistant') return [...entries.slice(0, -1), { ...last, text: last.text + event.text }]
      return [...entries, { kind: 'assistant', text: event.text }]
    }
    case 'tool':
      return [...entries, { kind: 'tool', toolId: event.toolId, toolName: event.toolName, toolInput: event.toolInput, status: 'running' }]
    case 'toolResult':
      return entries.map((entry) =>
        entry.kind === 'tool' && entry.toolId === event.toolId ? { ...entry, status: event.isError ? 'error' : 'ok' } : entry,
      )
    case 'done':
      return event.error ? [...entries, { kind: 'error', text: event.error }] : entries
  }
}
