export type ToolStatus = 'running' | 'ok' | 'error'

export type AssistantEntry =
  | { kind: 'user'; text: string }
  | { kind: 'assistant'; text: string }
  | { kind: 'tool'; toolId: string; toolName: string; toolInput: Record<string, unknown>; status: ToolStatus }
  | { kind: 'error'; text: string }

export type AssistantEvent =
  | { type: 'text'; text: string }
  | { type: 'tool'; toolId: string; toolName: string; toolInput: Record<string, unknown> }
  | { type: 'toolResult'; toolId: string; isError: boolean }
  | { type: 'done'; error?: string }

export type AssistantState = {
  available: boolean
  unavailableReason: string | null
  busy: boolean
  transcript: AssistantEntry[]
}

export type AssistantMessageRequest = {
  text: string
  projectId?: number
  contactId?: number
}
