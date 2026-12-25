import type { AssistantEntry } from '@/features/assistant/types'

export type AgentRunStatus = 'Running' | 'Succeeded' | 'Failed' | 'Cancelled' | 'Interrupted'

export type AgentRunSummary = {
  id: number
  agentId: number
  agentName: string
  status: AgentRunStatus
  inputs: Record<string, string>
  startedAt: string
  finishedAt: string | null
  error: string | null
}

export type Agent = {
  id: number
  name: string
  description: string | null
  prompt: string
  projectId: number | null
  projectName: string | null
  fields: string[]
  createdAt: string
  updatedAt: string
  lastRun: AgentRunSummary | null
}

export type AgentInput = {
  name: string
  description: string | null
  prompt: string
  projectId: number | null
}

export type AgentRunView = {
  run: AgentRunSummary
  prompt: string
  transcript: AssistantEntry[]
}

export const runStatusLabels: Record<AgentRunStatus, string> = {
  Running: 'Rodando',
  Succeeded: 'Concluído',
  Failed: 'Falhou',
  Cancelled: 'Parado',
  Interrupted: 'Interrompido',
}

export const runStatusClasses: Record<AgentRunStatus, string> = {
  Running: 'bg-sky-50 text-sky-700',
  Succeeded: 'bg-emerald-50 text-emerald-700',
  Failed: 'bg-red-50 text-red-700',
  Cancelled: 'bg-neutral-100 text-neutral-600',
  Interrupted: 'bg-amber-50 text-amber-700',
}
