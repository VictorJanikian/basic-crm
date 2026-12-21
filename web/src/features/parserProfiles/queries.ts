import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import type { ParserProfile, ParserProfileInput, ParserProfileTest } from './types'

const profilesKey = ['parser-profiles'] as const

export function useParserProfiles() {
  return useQuery({ queryKey: profilesKey, queryFn: () => api.get<ParserProfile[]>('/parser-profiles') })
}

function useInvalidateProfiles() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: profilesKey })
}

export function useSaveParserProfile() {
  const invalidate = useInvalidateProfiles()
  return useMutation({
    mutationFn: ({ id, input }: { id: number | null; input: ParserProfileInput }) =>
      id === null
        ? api.post<ParserProfile>('/parser-profiles', input)
        : api.put<ParserProfile>(`/parser-profiles/${id}`, input),
    onSuccess: invalidate,
  })
}

export function useRestoreParserProfile() {
  const invalidate = useInvalidateProfiles()
  return useMutation({
    mutationFn: (id: number) => api.post<ParserProfile>(`/parser-profiles/${id}/restore-default`),
    onSuccess: invalidate,
  })
}

export function useDeleteParserProfile() {
  const invalidate = useInvalidateProfiles()
  return useMutation({
    mutationFn: (id: number) => api.delete(`/parser-profiles/${id}`),
    onSuccess: invalidate,
  })
}

export function useReorderParserProfiles() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (profileIds: number[]) => api.put<ParserProfile[]>('/parser-profiles/order', { profileIds }),
    onSuccess: (profiles) => queryClient.setQueryData(profilesKey, profiles),
  })
}

export function useTestParserProfile() {
  return useMutation({
    mutationFn: (request: Pick<ParserProfileInput, 'format' | 'pattern' | 'dateFormat'> & { text: string }) =>
      api.post<ParserProfileTest>('/parser-profiles/test', request),
    meta: { inlineError: true },
  })
}
