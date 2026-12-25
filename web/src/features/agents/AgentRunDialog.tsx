import { useEffect, useRef } from 'react'
import { LoaderCircleIcon, SquareIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Skeleton } from '@/components/ui/skeleton'
import { AssistantEntryView } from '@/features/assistant/AssistantEntryView'
import { formatInstant } from '@/lib/format'
import { useAgentRun, useCancelAgentRun } from './queries'
import { RunStatusBadge } from './RunStatusBadge'

type AgentRunDialogProps = {
  runId: number | null
  onOpenChange: (open: boolean) => void
}

export function AgentRunDialog({ runId, onOpenChange }: AgentRunDialogProps) {
  const { data } = useAgentRun(runId)
  const cancel = useCancelAgentRun()
  const scrollRef = useRef<HTMLDivElement>(null)
  const running = data?.run.status === 'Running'
  const lastEntry = data?.transcript.at(-1)

  useEffect(() => {
    if (running) scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight })
  }, [running, data?.transcript.length, lastEntry])

  return (
    <Dialog open={runId !== null} onOpenChange={onOpenChange}>
      <DialogContent className="flex max-h-[85svh] flex-col gap-4 sm:max-w-2xl">
        <DialogHeader>
          <div className="flex items-center gap-2 pr-8">
            <DialogTitle className="flex-1 truncate">{data?.run.agentName ?? 'Execução'}</DialogTitle>
            {data && <RunStatusBadge status={data.run.status} />}
          </div>
          <DialogDescription>
            {data ? `Iniciado ${formatInstant(data.run.startedAt)}${data.run.finishedAt ? ` · terminou ${formatInstant(data.run.finishedAt)}` : ''}` : ' '}
          </DialogDescription>
        </DialogHeader>

        <div ref={scrollRef} className="-mx-6 flex-1 overflow-y-auto border-y border-neutral-100 px-6 py-4">
          {!data && (
            <div className="grid gap-3">
              <Skeleton className="h-10" />
              <Skeleton className="h-24" />
            </div>
          )}
          <div className="grid gap-3">
            {data?.transcript.map((entry, index) =>
              index === 0 && entry.kind === 'user' ? (
                <details key={index} className="rounded-lg bg-neutral-50 px-3 py-2 text-xs text-neutral-500">
                  <summary className="cursor-pointer select-none">Tarefa enviada</summary>
                  <p className="mt-2 whitespace-pre-wrap">{entry.text}</p>
                </details>
              ) : (
                <AssistantEntryView key={index} entry={entry} />
              ),
            )}
            {running && (
              <div className="flex items-center gap-2 text-sm text-neutral-400">
                <LoaderCircleIcon className="size-3.5 animate-spin" /> Trabalhando…
              </div>
            )}
            {data?.run.error && <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{data.run.error}</p>}
          </div>
        </div>

        {running && runId !== null && (
          <div className="flex justify-end">
            <Button variant="outline" size="sm" disabled={cancel.isPending} onClick={() => cancel.mutate(runId)}>
              <SquareIcon className="fill-current" /> Parar
            </Button>
          </div>
        )}
      </DialogContent>
    </Dialog>
  )
}
