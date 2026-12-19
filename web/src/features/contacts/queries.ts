import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { projectKeys } from '@/features/projects/queries'
import { interactionKeys } from '@/features/interactions/keys'
import type { InteractionInput } from '@/features/interactions/types'
import type { Contact, ContactInput, CreateContactInput } from './types'

export const contactKeys = {
  list: (projectId: number) => ['contacts', projectId] as const,
}

export function useContacts(projectId: number) {
  return useQuery({
    queryKey: contactKeys.list(projectId),
    queryFn: () => api.get<Contact[]>(`/projects/${projectId}/contacts`),
  })
}

function useRefreshProjectAndContacts(projectId: number) {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: contactKeys.list(projectId) }),
      queryClient.invalidateQueries({ queryKey: projectKeys.all }),
      queryClient.invalidateQueries({ queryKey: interactionKeys.all }),
    ])
}

export function useCreateContact(projectId: number) {
  const refresh = useRefreshProjectAndContacts(projectId)
  return useMutation({
    mutationFn: (input: CreateContactInput) => api.post<Contact>(`/projects/${projectId}/contacts`, input),
    onSuccess: refresh,
  })
}

export function useUpdateContact(projectId: number) {
  const refresh = useRefreshProjectAndContacts(projectId)
  return useMutation({
    mutationFn: ({ contactId, input }: { contactId: number; input: ContactInput }) =>
      api.put<Contact>(`/projects/${projectId}/contacts/${contactId}`, input),
    onSuccess: refresh,
  })
}

export function useDeleteContact(projectId: number) {
  const refresh = useRefreshProjectAndContacts(projectId)
  return useMutation({
    mutationFn: (contactId: number) => api.delete(`/projects/${projectId}/contacts/${contactId}`),
    onSuccess: refresh,
  })
}

export function useMoveContactStage(projectId: number) {
  const queryClient = useQueryClient()
  const listKey = contactKeys.list(projectId)

  return useMutation({
    mutationFn: ({ contactId, stageId, interaction }: { contactId: number; stageId: number; interaction?: InteractionInput }) =>
      api.put<Contact>(`/projects/${projectId}/contacts/${contactId}/stage`, { stageId, interaction }),
    onMutate: async ({ contactId, stageId }) => {
      await queryClient.cancelQueries({ queryKey: listKey })
      const previous = queryClient.getQueryData<Contact[]>(listKey)
      queryClient.setQueryData<Contact[]>(listKey, (contacts) =>
        contacts?.map((contact) =>
          contact.id === contactId ? { ...contact, stageId, stageChangedAt: new Date().toISOString() } : contact,
        ),
      )
      return { previous }
    },
    onError: (_error, _variables, context) => {
      if (context?.previous) queryClient.setQueryData(listKey, context.previous)
    },
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: listKey }),
        queryClient.invalidateQueries({ queryKey: projectKeys.detail(projectId) }),
        queryClient.invalidateQueries({ queryKey: interactionKeys.all }),
      ]),
  })
}
