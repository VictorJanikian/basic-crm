import { CheckCircle2Icon, CloudUploadIcon, HardDriveIcon, TriangleAlertIcon } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Skeleton } from '@/components/ui/skeleton'
import { Switch } from '@/components/ui/switch'
import { formatInstant } from '@/lib/format'
import { BackupFilesList } from './BackupFilesList'
import { GoogleDriveCard } from './GoogleDriveCard'
import { useBackupOverview, useRunBackup, useUpdateBackupSettings } from './queries'
import { locationLabels, type BackupOverview, type BackupRun, type BackupSettings } from './types'

const intervalOptions = [
  { hours: 6, label: 'A cada 6 horas' },
  { hours: 12, label: 'A cada 12 horas' },
  { hours: 24, label: 'Uma vez por dia' },
  { hours: 24 * 7, label: 'Uma vez por semana' },
]

const keepOptions = [5, 10, 15, 30, 60]

export function BackupSection() {
  const { data: overview, isLoading } = useBackupOverview()

  if (isLoading || !overview) {
    return (
      <div className="grid gap-3">
        <Skeleton className="h-16" />
        <Skeleton className="h-24" />
      </div>
    )
  }

  const local = overview.destinations.find((destination) => destination.location === 'Local')

  return (
    <div className="grid min-w-0 gap-6">
      <LastRunPanel overview={overview} />
      <AutomaticSettings settings={overview.settings} />

      <div className="grid gap-3">
        <h3 className="text-sm font-medium text-neutral-900">Onde os backups ficam</h3>
        <div className="flex items-start gap-3 rounded-xl border border-neutral-200 p-4">
          <HardDriveIcon className="mt-0.5 size-5 text-neutral-500" />
          <div className="min-w-0">
            <p className="text-sm font-medium text-neutral-900">Neste computador</p>
            <p className="truncate font-mono text-xs text-neutral-500" title={local?.detail ?? undefined}>
              {local?.detail}
            </p>
          </div>
        </div>
        <GoogleDriveCard />
      </div>

      <BackupFilesList />
    </div>
  )
}

function LastRunPanel({ overview }: { overview: BackupOverview }) {
  const run = useRunBackup()
  const { lastRun, nextAutomaticRunAt } = overview

  function handleRun() {
    run.mutate(undefined, {
      onSuccess: (result) => {
        if (result.succeeded) toast.success('Backup feito')
        else if (result.savedSomewhere) toast.warning('Backup feito, mas com problemas em um dos locais')
        else toast.error(result.error ?? 'O backup falhou')
      },
    })
  }

  return (
    <div className="flex items-center justify-between gap-4 rounded-xl bg-neutral-50 p-4">
      <div className="grid gap-1">
        {lastRun ? <LastRunSummary run={lastRun} /> : <p className="text-sm text-neutral-700">Nenhum backup feito ainda.</p>}
        {nextAutomaticRunAt && (
          <p className="text-xs text-neutral-500">Próximo backup automático: {formatInstant(nextAutomaticRunAt)}</p>
        )}
      </div>
      <Button onClick={handleRun} disabled={run.isPending}>
        <CloudUploadIcon /> {run.isPending ? 'Fazendo backup…' : 'Fazer backup agora'}
      </Button>
    </div>
  )
}

function LastRunSummary({ run }: { run: BackupRun }) {
  const problems = run.error ? [run.error] : run.results.filter((result) => !result.succeeded).map((result) => `${locationLabels[result.location]}: ${result.error}`)

  return (
    <div className="grid gap-1">
      <p className="flex items-center gap-1.5 text-sm text-neutral-800">
        {run.succeeded ? (
          <CheckCircle2Icon className="size-4 text-emerald-600" />
        ) : (
          <TriangleAlertIcon className="size-4 text-amber-600" />
        )}
        Último backup: {formatInstant(run.at)}
        {run.trigger === 'Automatic' && <span className="text-neutral-500">(automático)</span>}
      </p>
      {run.results.some((result) => result.succeeded) && (
        <p className="text-xs text-neutral-500">
          Salvo em: {run.results.filter((result) => result.succeeded).map((result) => locationLabels[result.location]).join(' e ')}
        </p>
      )}
      {problems.map((problem) => (
        <p key={problem} className="text-xs text-amber-700">
          {problem}
        </p>
      ))}
    </div>
  )
}

function AutomaticSettings({ settings }: { settings: BackupSettings }) {
  const update = useUpdateBackupSettings()
  const save = (changes: Partial<BackupSettings>) => update.mutate({ ...settings, ...changes })
  const intervals = intervalOptions.some((option) => option.hours === settings.intervalHours)
    ? intervalOptions
    : [...intervalOptions, { hours: settings.intervalHours, label: `A cada ${settings.intervalHours} horas` }]
  const keeps = keepOptions.includes(settings.keepLast) ? keepOptions : [...keepOptions, settings.keepLast].sort((a, b) => a - b)

  return (
    <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
      <label className="flex items-center gap-2.5 text-sm text-neutral-800">
        <Switch checked={settings.autoEnabled} onCheckedChange={(autoEnabled) => save({ autoEnabled })} disabled={update.isPending} />
        Backup automático
      </label>
      <Select
        value={String(settings.intervalHours)}
        onValueChange={(value) => save({ intervalHours: Number(value) })}
        disabled={!settings.autoEnabled || update.isPending}
      >
        <SelectTrigger size="sm" className="w-48" aria-label="Frequência do backup automático">
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          {intervals.map((option) => (
            <SelectItem key={option.hours} value={String(option.hours)}>
              {option.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
      <div className="flex items-center gap-2 text-sm text-neutral-600">
        Guardar os últimos
        <Select value={String(settings.keepLast)} onValueChange={(value) => save({ keepLast: Number(value) })} disabled={update.isPending}>
          <SelectTrigger size="sm" className="w-20" aria-label="Quantidade de backups guardados">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {keeps.map((keep) => (
              <SelectItem key={keep} value={String(keep)}>
                {keep}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        em cada local
      </div>
    </div>
  )
}
