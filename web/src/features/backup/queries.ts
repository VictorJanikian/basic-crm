import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import type { BackupFile, BackupList, BackupOverview, BackupRun, BackupSettings, GoogleDriveStatus } from './types'

const backupKeys = {
  all: ['backup'] as const,
  overview: ['backup', 'overview'] as const,
  files: ['backup', 'files'] as const,
  google: ['backup', 'google'] as const,
}

export function useBackupOverview() {
  return useQuery({ queryKey: backupKeys.overview, queryFn: () => api.get<BackupOverview>('/backup') })
}

export function useBackupFiles() {
  return useQuery({ queryKey: backupKeys.files, queryFn: () => api.get<BackupList>('/backup/files') })
}

export function useGoogleDriveStatus() {
  return useQuery({ queryKey: backupKeys.google, queryFn: () => api.get<GoogleDriveStatus>('/backup/google') })
}

function useInvalidateBackup() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: backupKeys.all })
}

export function useUpdateBackupSettings() {
  const invalidate = useInvalidateBackup()
  return useMutation({
    mutationFn: (settings: BackupSettings) => api.put<BackupSettings>('/backup/settings', settings),
    onSuccess: invalidate,
  })
}

export function useRunBackup() {
  const invalidate = useInvalidateBackup()
  return useMutation({ mutationFn: () => api.post<BackupRun>('/backup/run'), onSuccess: invalidate })
}

export function useRestoreBackup() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (file: BackupFile) =>
      api.post<{ restoredFileName: string; safetyBackupFileName: string | null }>('/backup/restore', {
        location: file.location,
        id: file.id,
      }),
    onSuccess: () => queryClient.invalidateQueries(),
  })
}

export function useSaveGoogleClient() {
  const invalidate = useInvalidateBackup()
  return useMutation({ mutationFn: (json: string) => api.put<void>('/backup/google/client', { json }), onSuccess: invalidate })
}

export function useRemoveGoogleClient() {
  const invalidate = useInvalidateBackup()
  return useMutation({ mutationFn: () => api.delete('/backup/google/client'), onSuccess: invalidate })
}

export function useAuthorizeGoogle() {
  return useMutation({ mutationFn: () => api.post<{ url: string }>('/backup/google/authorize') })
}

export function useDisconnectGoogle() {
  const invalidate = useInvalidateBackup()
  return useMutation({ mutationFn: () => api.post<void>('/backup/google/disconnect'), onSuccess: invalidate })
}
