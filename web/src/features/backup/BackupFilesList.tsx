import { useState } from 'react'
import { CloudIcon, HardDriveIcon, HistoryIcon } from 'lucide-react'
import { toast } from 'sonner'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { formatFileSize, formatInstant } from '@/lib/format'
import { useBackupFiles, useRestoreBackup } from './queries'
import { locationLabels, type BackupFile } from './types'

const initiallyVisible = 10

export function BackupFilesList() {
  const { data, isLoading } = useBackupFiles()
  const [restoring, setRestoring] = useState<BackupFile | null>(null)
  const [showAll, setShowAll] = useState(false)

  if (isLoading || !data) return <Skeleton className="h-24" />

  const visible = showAll ? data.files : data.files.slice(0, initiallyVisible)

  return (
    <div className="grid gap-3">
      <h3 className="text-sm font-medium text-neutral-900">Backups guardados</h3>
      {data.errors.map((error) => (
        <p key={error.location} className="text-xs text-amber-700">
          Não foi possível listar os backups em {locationLabels[error.location]}: {error.error}
        </p>
      ))}
      {data.files.length === 0 ? (
        <p className="text-sm text-neutral-500">Nenhum backup ainda.</p>
      ) : (
        <ul className="divide-y divide-neutral-100 rounded-xl border border-neutral-200">
          {visible.map((file) => (
            <li key={`${file.location}-${file.id}`} className="flex items-center gap-3 px-4 py-2.5">
              {file.location === 'Local' ? (
                <HardDriveIcon className="size-4 shrink-0 text-neutral-400" aria-label={locationLabels.Local} />
              ) : (
                <CloudIcon className="size-4 shrink-0 text-neutral-400" aria-label={locationLabels.GoogleDrive} />
              )}
              <div className="min-w-0 flex-1">
                <p className="text-sm text-neutral-900 tabular-nums">
                  {formatInstant(file.createdAt)}
                  {file.fileName.includes('antes-de-restaurar') && (
                    <span className="ml-2 text-xs text-neutral-500">cópia feita antes de uma restauração</span>
                  )}
                </p>
                <p className="truncate text-xs text-neutral-500">
                  {locationLabels[file.location]} · {formatFileSize(file.sizeBytes)}
                </p>
              </div>
              <Button variant="ghost" size="sm" onClick={() => setRestoring(file)}>
                <HistoryIcon /> Restaurar
              </Button>
            </li>
          ))}
        </ul>
      )}
      {data.files.length > initiallyVisible && (
        <Button variant="link" size="sm" className="justify-self-start px-0" onClick={() => setShowAll((value) => !value)}>
          {showAll ? 'Mostrar menos' : `Mostrar todos (${data.files.length})`}
        </Button>
      )}

      <RestoreDialog file={restoring} onClose={() => setRestoring(null)} />
    </div>
  )
}

function RestoreDialog({ file, onClose }: { file: BackupFile | null; onClose: () => void }) {
  const restore = useRestoreBackup()

  function handleRestore() {
    if (!file) return
    restore.mutate(file, {
      onSuccess: () => {
        toast.success('Backup restaurado', { description: 'Uma cópia dos dados anteriores foi guardada neste computador.' })
        onClose()
      },
    })
  }

  return (
    <AlertDialog open={file !== null} onOpenChange={(open) => !open && !restore.isPending && onClose()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Restaurar o backup de {file && formatInstant(file.createdAt)}?</AlertDialogTitle>
          <AlertDialogDescription>
            Todos os dados atuais (projetos, contatos e conversas) serão substituídos pelos deste backup. Antes disso, uma cópia
            do que existe agora é guardada neste computador, para você poder voltar atrás.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={restore.isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            onClick={(event) => {
              event.preventDefault()
              handleRestore()
            }}
            disabled={restore.isPending}
          >
            {restore.isPending ? 'Restaurando…' : 'Restaurar'}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
