import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { projectKeys } from '@/features/projects/queries'
import type { ProjectDetail } from '@/features/projects/types'
import type { Stage, StageInput } from './types'

function useInvalidateProject(projectId: number) {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: projectKeys.detail(projectId) })
}

export function useCreateStage(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: (input: StageInput) => api.post<Stage>(`/projects/${projectId}/stages`, input),
    onSuccess: invalidate,
  })
}

export function useUpdateStage(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: ({ stageId, input }: { stageId: number; input: StageInput }) =>
      api.put<Stage>(`/projects/${projectId}/stages/${stageId}`, input),
    onSuccess: invalidate,
  })
}

export function useDeleteStage(projectId: number) {
  const invalidate = useInvalidateProject(projectId)
  return useMutation({
    mutationFn: (stageId: number) => api.delete(`/projects/${projectId}/stages/${stageId}`),
    onSuccess: invalidate,
  })
}

export function useReorderStages(projectId: number) {
  const queryClient = useQueryClient()
  const detailKey = projectKeys.detail(projectId)

  return useMutation({
    mutationFn: (stageIds: number[]) => api.put<Stage[]>(`/projects/${projectId}/stages/order`, { stageIds }),
    onMutate: async (stageIds) => {
      await queryClient.cancelQueries({ queryKey: detailKey })
      const previous = queryClient.getQueryData<ProjectDetail>(detailKey)
      if (previous) {
        const byId = new Map(previous.stages.map((stage) => [stage.id, stage]))
        const stages = stageIds.map((id, index) => ({ ...byId.get(id)!, order: index + 1 }))
        queryClient.setQueryData<ProjectDetail>(detailKey, { ...previous, stages })
      }
      return { previous }
    },
    onError: (_error, _stageIds, context) => {
      if (context?.previous) queryClient.setQueryData(detailKey, context.previous)
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: detailKey }),
  })
}
