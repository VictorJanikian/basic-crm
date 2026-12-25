import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { assistantApi, streamMessage } from './api'
import { changesCrmData } from './toolLabels'
import { applyEvent } from './transcript'
import type { AssistantEntry, AssistantMessageRequest, AssistantState } from './types'

const assistantKey = ['assistant'] as const
const busyPollingMs = 2000

/**
 * A conversa guardada no servidor é a fonte da verdade; durante uma resposta a tela mostra a versão
 * que vai montando com os eventos e, no fim, grava o resultado no cache.
 */
export function useAssistant() {
  const queryClient = useQueryClient()
  const [live, setLive] = useState<AssistantEntry[] | null>(null)
  const streaming = live !== null

  const state = useQuery({
    queryKey: assistantKey,
    queryFn: assistantApi.state,
    staleTime: 0,
    refetchInterval: (query) => (query.state.data?.busy && !streaming ? busyPollingMs : false),
  })

  const entries = live ?? state.data?.transcript ?? []
  const busy = streaming || (state.data?.busy ?? false)

  async function send(request: AssistantMessageRequest) {
    let current: AssistantEntry[] = [...entries, { kind: 'user', text: request.text.trim() }]
    let changedData = false
    setLive(current)

    try {
      await streamMessage(request, (event) => {
        if (event.type === 'tool' && changesCrmData(event.toolName)) changedData = true
        current = applyEvent(current, event)
        setLive(current)
      })
    } catch (error) {
      current = [...current, { kind: 'error', text: error instanceof Error ? error.message : String(error) }]
    } finally {
      queryClient.setQueryData<AssistantState>(assistantKey, (previous) =>
        previous ? { ...previous, busy: false, transcript: current } : previous,
      )
      setLive(null)
      if (changedData) await queryClient.invalidateQueries({ predicate: (query) => query.queryKey[0] !== assistantKey[0] })
    }
  }

  async function stop() {
    try {
      await assistantApi.interrupt()
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Não foi possível parar o assistente.')
    }
  }

  async function reset() {
    await assistantApi.reset()
    queryClient.setQueryData<AssistantState>(assistantKey, (previous) =>
      previous ? { ...previous, busy: false, transcript: [] } : previous,
    )
  }

  return { state: state.data, isLoading: state.isLoading, entries, busy, streaming, send, stop, reset }
}
