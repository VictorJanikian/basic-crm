import { CheckIcon, LoaderCircleIcon, XIcon } from 'lucide-react'
import { cn } from '@/lib/utils'
import { AssistantMarkdown } from './AssistantMarkdown'
import { toolLabel } from './toolLabels'
import type { AssistantEntry } from './types'

export function AssistantEntryView({ entry }: { entry: AssistantEntry }) {
  switch (entry.kind) {
    case 'user':
      return (
        <div className="ml-10 justify-self-end rounded-2xl rounded-br-md bg-neutral-900 px-3.5 py-2 text-sm whitespace-pre-wrap text-white">
          {entry.text}
        </div>
      )
    case 'assistant':
      return (
        <div className="text-sm leading-relaxed text-neutral-700">
          <AssistantMarkdown text={entry.text} />
        </div>
      )
    case 'tool':
      return (
        <div className="flex items-center gap-1.5 text-xs text-neutral-400">
          {entry.status === 'running' && <LoaderCircleIcon className="size-3 shrink-0 animate-spin" />}
          {entry.status === 'ok' && <CheckIcon className="size-3 shrink-0 text-emerald-500" />}
          {entry.status === 'error' && <XIcon className="size-3 shrink-0 text-red-500" />}
          <span className={cn('truncate', entry.status === 'error' && 'text-red-500')}>{toolLabel(entry.toolName, entry.toolInput)}</span>
        </div>
      )
    case 'error':
      return <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{entry.text}</p>
  }
}
