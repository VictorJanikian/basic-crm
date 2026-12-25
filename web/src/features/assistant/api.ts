import { ApiError, api } from '@/lib/api'
import type { AssistantEvent, AssistantMessageRequest, AssistantState } from './types'

export const assistantApi = {
  state: () => api.get<AssistantState>('/assistant'),
  interrupt: () => api.post<void>('/assistant/interrupt'),
  reset: () => api.delete('/assistant'),
}

/** A resposta chega como server-sent events; EventSource não serve porque só faz GET. */
export async function streamMessage(request: AssistantMessageRequest, onEvent: (event: AssistantEvent) => void) {
  const response = await fetch('/api/assistant/messages', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })

  if (!response.ok || !response.body) {
    const problem = (await response.json().catch(() => ({}))) as { title?: string; detail?: string }
    throw new ApiError(response.status, problem.detail ?? problem.title ?? 'Não foi possível falar com o assistente.')
  }

  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  for (;;) {
    const { value, done } = await reader.read()
    if (done) break
    buffer += value

    let separator = buffer.indexOf('\n\n')
    while (separator >= 0) {
      const data = buffer
        .slice(0, separator)
        .split('\n')
        .filter((line) => line.startsWith('data:'))
        .map((line) => line.slice(5).trimStart())
        .join('\n')
      buffer = buffer.slice(separator + 2)
      if (data) onEvent(JSON.parse(data) as AssistantEvent)
      separator = buffer.indexOf('\n\n')
    }
  }
}
