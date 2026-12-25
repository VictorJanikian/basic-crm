import { useEffect, useRef } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { changesCrmData } from '@/features/assistant/toolLabels'
import { api } from '@/lib/api'
import type { Agent, AgentInput, AgentRunSummary, AgentRunView } from './types'

const agentsKey = ['agents'] as const
const runsKey = ['agents', 'runs'] as const
const runPollingMs = 1500

export function useAgents() {
  return useQuery({
    queryKey: agentsKey,
    queryFn: () => api.get<Agent[]>('/agents'),
    refetchInterval: (query) => (query.state.data?.some((agent) => agent.lastRun?.status === 'Running') ? runPollingMs * 2 : false),
  })
}

export function useAgentRuns() {
  return useQuery({
    queryKey: runsKey,
    queryFn: () => api.get<AgentRunSummary[]>('/agents/runs?limit=20'),
    refetchInterval: (query) => (query.state.data?.some((run) => run.status === 'Running') ? runPollingMs * 2 : false),
  })
}

/** Acompanha uma execução enquanto roda; ao terminar, atualiza as telas se o agente mexeu nos dados. */
export function useAgentRun(runId: number | null) {
  const queryClient = useQueryClient()
  const run = useQuery({
    queryKey: [...runsKey, runId],
    queryFn: () => api.get<AgentRunView>(`/agents/runs/${runId}`),
    enabled: runId !== null,
    refetchInterval: (query) => (query.state.data?.run.status === 'Running' ? runPollingMs : false),
  })

  const wasRunning = useRef(false)
  const status = run.data?.run.status
  useEffect(() => {
    if (status === 'Running') {
      wasRunning.current = true
      return
    }
    if (!wasRunning.current || !run.data) return
    wasRunning.current = false
    const changedData = run.data.transcript.some((entry) => entry.kind === 'tool' && changesCrmData(entry.toolName))
    void queryClient.invalidateQueries({ queryKey: agentsKey })
    if (changedData) void queryClient.invalidateQueries({ predicate: (query) => query.queryKey[0] !== agentsKey[0] && query.queryKey[0] !== 'assistant' })
  }, [status, run.data, queryClient])

  return run
}

export function useSaveAgent(agentId?: number) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: AgentInput) => (agentId ? api.put<Agent>(`/agents/${agentId}`, input) : api.post<Agent>('/agents', input)),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: agentsKey }),
  })
}

export function useDeleteAgent() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (agentId: number) => api.delete(`/agents/${agentId}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: agentsKey }),
  })
}

export function useStartAgentRun() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ agentId, inputs }: { agentId: number; inputs: Record<string, string> }) =>
      api.post<AgentRunView>(`/agents/${agentId}/runs`, { inputs }),
    onSuccess: (view) => {
      queryClient.setQueryData([...runsKey, view.run.id], view)
      void queryClient.invalidateQueries({ queryKey: agentsKey })
    },
  })
}

export function useCancelAgentRun() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (runId: number) => api.post<void>(`/agents/runs/${runId}/cancel`),
    onSuccess: (_, runId) => queryClient.invalidateQueries({ queryKey: [...runsKey, runId] }),
  })
}
