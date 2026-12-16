import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { projectKeys } from '@/features/projects/queries'
import { contactKeys } from '@/features/contacts/queries'
import type { CreateCustomFieldInput, CustomField, UpdateCustomFieldInput } from './types'

function useInvalidateProject(projectId: number) {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: projectKeys.detail(projectId) }),
      queryClient.invalidateQueries({ queryKey: contactKeys.list(projectId) }),
    ])
}

export function useCreateCustomField(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: (input: CreateCustomFieldInput) => api.post<CustomField>(`/projects/${projectId}/custom-fields`, input),
    onSuccess: invalidate,
  })
}

export function useUpdateCustomField(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: ({ fieldId, input }: { fieldId: number; input: UpdateCustomFieldInput }) =>
      api.put<CustomField>(`/projects/${projectId}/custom-fields/${fieldId}`, input),
    onSuccess: invalidate,
  })
}

export function useDeleteCustomField(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: (fieldId: number) => api.delete(`/projects/${projectId}/custom-fields/${fieldId}`),
    onSuccess: invalidate,
  })
}
