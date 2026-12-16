import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import type { ProjectDetail, ProjectInput, ProjectSummary } from './types'

export const projectKeys = {
  all: ['projects'] as const,
  list: (includeArchived: boolean) => ['projects', 'list', { includeArchived }] as const,
  detail: (projectId: number) => ['projects', 'detail', projectId] as const,
}

export function useProjects(includeArchived = true) {
  return useQuery({
    queryKey: projectKeys.list(includeArchived),
    queryFn: () => api.get<ProjectSummary[]>(`/projects?includeArchived=${includeArchived}`),
  })
}

export function useProject(projectId: number) {
  return useQuery({
    queryKey: projectKeys.detail(projectId),
    queryFn: () => api.get<ProjectDetail>(`/projects/${projectId}`),
  })
}

function useInvalidateProjects() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: projectKeys.all })
}

export function useCreateProject() {
  const invalidate = useInvalidateProjects()
  return useMutation({
    mutationFn: (input: ProjectInput) => api.post<ProjectDetail>('/projects', input),
    onSuccess: invalidate,
  })
}

export function useUpdateProject(projectId: number) {
  const invalidate = useInvalidateProjects()
  return useMutation({
    mutationFn: (input: ProjectInput) => api.put<ProjectDetail>(`/projects/${projectId}`, input),
    onSuccess: invalidate,
  })
}

export function useSetProjectArchived(projectId: number) {
  const invalidate = useInvalidateProjects()
  return useMutation({
    mutationFn: (archived: boolean) => api.post<void>(`/projects/${projectId}/${archived ? 'archive' : 'unarchive'}`),
    onSuccess: invalidate,
  })
}

export function useDeleteProject(projectId: number) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => api.delete(`/projects/${projectId}`),
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: projectKeys.detail(projectId) })
      return queryClient.invalidateQueries({ queryKey: projectKeys.all })
    },
  })
}
