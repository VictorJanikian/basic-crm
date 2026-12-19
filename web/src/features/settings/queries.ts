import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'

type MyNames = { names: string[] }

const myNamesKey = ['settings', 'my-names'] as const

export function useMyNames() {
  return useQuery({
    queryKey: myNamesKey,
    queryFn: () => api.get<MyNames>('/settings/my-names'),
    select: (data) => data.names,
  })
}

export function useUpdateMyNames() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (names: string[]) => api.put<MyNames>('/settings/my-names', { names }),
    onSuccess: (saved) => queryClient.setQueryData(myNamesKey, saved),
  })
}
