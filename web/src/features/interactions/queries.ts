import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { contactKeys } from '@/features/contacts/queries'
import { api } from '@/lib/api'
import { interactionKeys } from './keys'
import type { ContactHistory, ConversationPreview, Interaction, InteractionInput, RecentInteraction } from './types'

const basePath = (projectId: number, contactId: number) => `/projects/${projectId}/contacts/${contactId}/interactions`

export function useContactHistory(projectId: number, contactId: number) {
  return useQuery({
    queryKey: interactionKeys.history(contactId),
    queryFn: () => api.get<ContactHistory>(`/projects/${projectId}/contacts/${contactId}/history`),
  })
}

export function useRecentInteractions(projectId: number) {
  return useQuery({
    queryKey: interactionKeys.recent(projectId),
    queryFn: () => api.get<RecentInteraction[]>(`/projects/${projectId}/interactions/recent`),
  })
}

export function usePreviewConversation() {
  return useMutation({
    mutationFn: (text: string) => api.post<ConversationPreview>('/conversations/preview', { text }),
  })
}

function useRefreshInteractions(projectId: number) {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: interactionKeys.all }),
      queryClient.invalidateQueries({ queryKey: contactKeys.list(projectId) }),
    ])
}

export function useSaveInteraction(projectId: number, contactId: number) {
  const refresh = useRefreshInteractions(projectId)
  return useMutation({
    mutationFn: ({ interactionId, input }: { interactionId: number | null; input: InteractionInput }) =>
      interactionId === null
        ? api.post<Interaction>(basePath(projectId, contactId), input)
        : api.put<Interaction>(`${basePath(projectId, contactId)}/${interactionId}`, input),
    onSuccess: refresh,
  })
}

export function useDeleteInteraction(projectId: number, contactId: number) {
  const refresh = useRefreshInteractions(projectId)
  return useMutation({
    mutationFn: (interactionId: number) => api.delete(`${basePath(projectId, contactId)}/${interactionId}`),
    onSuccess: refresh,
  })
}
