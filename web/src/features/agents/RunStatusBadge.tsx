import { LoaderCircleIcon } from 'lucide-react'
import { cn } from '@/lib/utils'
import { runStatusClasses, runStatusLabels, type AgentRunStatus } from './types'

export function RunStatusBadge({ status }: { status: AgentRunStatus }) {
  return (
    <span className={cn('inline-flex shrink-0 items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium', runStatusClasses[status])}>
      {status === 'Running' && <LoaderCircleIcon className="size-3 animate-spin" />}
      {runStatusLabels[status]}
    </span>
  )
}
