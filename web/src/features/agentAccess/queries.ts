import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import type { ApiKeyStatus, GeneratedApiKey } from './types'

const apiKeyKey = ['api-key'] as const

export function useApiKeyStatus() {
  return useQuery({ queryKey: apiKeyKey, queryFn: () => api.get<ApiKeyStatus>('/api-key') })
}

export function useGenerateApiKey() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => api.post<GeneratedApiKey>('/api-key'),
    onSuccess: ({ status }) => queryClient.setQueryData(apiKeyKey, status),
  })
}

export function useRevokeApiKey() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => api.delete('/api-key'),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: apiKeyKey }),
  })
}
