import { ArrowRightIcon, PencilIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import type { Stage } from '@/features/stages/types'
import { formatDay, formatTime, isSameDay } from '@/lib/format'
import { cn } from '@/lib/utils'
import { ChannelIcon } from './ChannelIcon'
import { buildTimeline } from './timeline'
import { channelLabels, type ContactHistory, type Interaction, type Message, type StageTransition } from './types'

type ContactTimelineProps = {
  history: ContactHistory
  stages: Stage[]
  onEditInteraction: (interaction: Interaction) => void
}

export function ContactTimeline({ history, stages, onEditInteraction }: ContactTimelineProps) {
  const items = buildTimeline(history)

  return (
    <ol className="grid gap-4">
      {items.map((item, index) => (
        <li key={item.key} className="grid gap-4">
          {startsNewDay(item.at, items[index - 1]?.at) && <DayDivider dateTime={item.at} />}
          {item.kind === 'transition' ? (
            <TransitionMark transition={item.transition} stages={stages} />
          ) : (
            <InteractionCard interaction={item.interaction} onEdit={() => onEditInteraction(item.interaction)} />
          )}
        </li>
      ))}
    </ol>
  )
}

function startsNewDay(current: string, previous: string | null | undefined) {
  return !previous || !isSameDay(new Date(current), new Date(previous))
}

function DayDivider({ dateTime }: { dateTime: string }) {
  return (
    <div className="flex items-center gap-4 pt-4 text-xs font-medium text-neutral-500">
      <span className="h-px flex-1 bg-neutral-100" />
      <span className="first-letter:uppercase">{formatDay(dateTime)}</span>
      <span className="h-px flex-1 bg-neutral-100" />
    </div>
  )
}

function TransitionMark({ transition, stages }: { transition: StageTransition; stages: Stage[] }) {
  return (
    <div className="flex flex-wrap items-center justify-center gap-2 text-xs text-neutral-500">
      {transition.fromStageName ? (
        <>
          <StageLabel name={transition.fromStageName} stageId={transition.fromStageId} stages={stages} />
          <ArrowRightIcon className="size-3 text-neutral-400" aria-label="para" />
        </>
      ) : (
        <span>Entrou em</span>
      )}
      <StageLabel name={transition.toStageName} stageId={transition.toStageId} stages={stages} />
      <span className="text-neutral-400 tabular-nums">{formatTime(transition.at)}</span>
    </div>
  )
}

function StageLabel({ name, stageId, stages }: { name: string; stageId: number | null; stages: Stage[] }) {
  const color = stages.find((stage) => stage.id === stageId)?.color ?? '#a3a3a3'
  return (
    <span className="flex items-center gap-1.5 font-medium text-neutral-700">
      <span className="size-2 rounded-full" style={{ backgroundColor: color }} />
      {name}
    </span>
  )
}

function InteractionCard({ interaction, onEdit }: { interaction: Interaction; onEdit: () => void }) {
  const { messages, summary, rawText, channel, occurredAt } = interaction
  return (
    <article className="group rounded-2xl border border-neutral-200 px-5 py-4">
      <header className="flex items-center gap-2 text-xs text-neutral-500">
        <ChannelIcon channel={channel} className="size-4" />
        <span className="font-medium text-neutral-700">{channelLabels[channel]}</span>
        <span className="tabular-nums">{formatTime(occurredAt)}</span>
        <Button
          variant="ghost"
          size="xs"
          className="ml-auto opacity-0 group-focus-within:opacity-100 group-hover:opacity-100"
          onClick={onEdit}
        >
          <PencilIcon /> Editar
        </Button>
      </header>
      {summary && <p className="mt-2 text-sm text-neutral-800">{summary}</p>}
      {messages.length > 0 ? (
        <ol className="mt-3 grid gap-1">
          {messages.map((message, index) => (
            <MessageRow key={message.id} message={message} previous={messages[index - 1]} interactionDate={occurredAt} />
          ))}
        </ol>
      ) : (
        rawText && <p className="mt-3 rounded-xl bg-neutral-50 p-3 text-sm break-words whitespace-pre-wrap text-neutral-700">{rawText}</p>
      )}
    </article>
  )
}

function MessageRow({ message, previous, interactionDate }: { message: Message; previous: Message | undefined; interactionDate: string }) {
  const mine = message.sender === 'Me'
  const dayChanged = message.sentAt !== null && startsNewDay(message.sentAt, previous?.sentAt ?? interactionDate)
  return (
    <li className={cn('grid gap-1', previous && previous.sender !== message.sender && 'mt-2')}>
      {dayChanged && <span className="py-1 text-center text-xs text-neutral-500 first-letter:uppercase">{formatDay(message.sentAt!)}</span>}
      <div className={cn('flex items-end gap-2', mine && 'flex-row-reverse')}>
        <p
          className={cn(
            'max-w-[75%] rounded-2xl px-3 py-2 text-sm break-words whitespace-pre-wrap',
            mine ? 'rounded-br-md bg-neutral-900 text-white' : 'rounded-bl-md bg-neutral-100 text-neutral-900',
          )}
        >
          {message.text}
        </p>
        {message.sentAt && message.sentAt !== previous?.sentAt && (
          <time className="pb-1 text-[11px] text-neutral-400 tabular-nums">{formatTime(message.sentAt)}</time>
        )}
      </div>
    </li>
  )
}
