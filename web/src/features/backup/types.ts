export type BackupLocation = 'Local' | 'GoogleDrive'
export type BackupTrigger = 'Manual' | 'Automatic' | 'BeforeRestore'

export const locationLabels: Record<BackupLocation, string> = {
  Local: 'Neste computador',
  GoogleDrive: 'Google Drive',
}

export type BackupSettings = { autoEnabled: boolean; intervalHours: number; keepLast: number }

export type BackupRun = {
  at: string
  trigger: BackupTrigger
  fileName: string | null
  error: string | null
  results: { location: BackupLocation; succeeded: boolean; error: string | null }[]
  succeeded: boolean
  savedSomewhere: boolean
}

export type BackupOverview = {
  settings: BackupSettings
  lastRun: BackupRun | null
  nextAutomaticRunAt: string | null
  destinations: { location: BackupLocation; available: boolean; detail: string | null; problem: string | null }[]
}

export type BackupFile = { location: BackupLocation; id: string; fileName: string; createdAt: string; sizeBytes: number }

export type BackupList = { files: BackupFile[]; errors: { location: BackupLocation; error: string }[] }

export type GoogleDriveStatus = { clientConfigured: boolean; connected: boolean; accountEmail: string | null; problem: string | null }
