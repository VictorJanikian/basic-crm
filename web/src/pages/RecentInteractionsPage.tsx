import { Link } from 'react-router'
import { ArrowLeftIcon } from 'lucide-react'
import { Skeleton } from '@/components/ui/skeleton'
import { ChannelIcon } from '@/features/interactions/ChannelIcon'
import { useRecentInteractions } from '@/features/interactions/queries'
import { channelLabels, type RecentInteraction } from '@/features/interactions/types'
import { useProject } from '@/features/projects/queries'
import { useProjectIdParam } from '@/features/projects/useProjectIdParam'
import type { Stage } from '@/features/stages/types'
import { formatDay, formatTime } from '@/lib/format'
import { NotFoundState } from './NotFoundState'

export function RecentInteractionsPage() {
  const projectId = useProjectIdParam()
  const { data: project, isLoading } = useProject(projectId)
  const { data: interactions } = useRecentInteractions(projectId)

  if (!isLoading && !project) return <NotFoundState />

  return (
    <div className="mx-auto max-w-3xl px-10 py-10">
      <Link to={`/projects/${projectId}`} className="inline-flex items-center gap-1.5 text-sm text-neutral-500 transition-colors hover:text-neutral-900">
        <ArrowLeftIcon className="size-4" /> {project?.name}
      </Link>
      <h1 className="mt-3 text-2xl font-semibold tracking-tight">Interações recentes</h1>

      <div className="mt-8">
        {!interactions || !project ? (
          <Skeleton className="h-64" />
        ) : interactions.length === 0 ? (
          <p className="rounded-xl border border-dashed border-neutral-200 px-6 py-12 text-center text-sm text-neutral-500">
            Nenhuma interação registrada neste projeto ainda.
          </p>
        ) : (
          <ul className="divide-y divide-neutral-100 border-y border-neutral-100">
            {interactions.map((interaction) => (
              <RecentInteractionRow
                key={interaction.id}
                projectId={projectId}
                interaction={interaction}
                stage={project.stages.find((stage) => stage.id === interaction.stageId)}
              />
            ))}
          </ul>
        )}
      </div>
    </div>
  )
}

type RecentInteractionRowProps = { projectId: number; interaction: RecentInteraction; stage: Stage | undefined }

function RecentInteractionRow({ projectId, interaction, stage }: RecentInteractionRowProps) {
  return (
    <li>
      <Link
        to={`/projects/${projectId}/contacts/${interaction.contactId}`}
        className="flex items-start gap-4 rounded-lg px-3 py-4 transition-colors hover:bg-neutral-50 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        <span title={channelLabels[interaction.channel]} className="mt-0.5 text-neutral-500">
          <ChannelIcon channel={interaction.channel} className="size-4" />
          <span className="sr-only">{channelLabels[interaction.channel]}</span>
        </span>
        <span className="grid min-w-0 flex-1 gap-0.5">
          <span className="flex items-center gap-3">
            <span className="truncate text-sm font-medium text-neutral-900">{interaction.contactName}</span>
            {stage && (
              <span className="flex shrink-0 items-center gap-1.5 text-xs text-neutral-500">
                <span className="size-2 rounded-full" style={{ backgroundColor: stage.color }} />
                {stage.name}
              </span>
            )}
          </span>
          <span className="truncate text-sm text-neutral-600">{describe(interaction)}</span>
        </span>
        <span className="shrink-0 text-right text-xs text-neutral-500 tabular-nums">
          <span className="block first-letter:uppercase">{formatDay(interaction.occurredAt)}</span>
          {formatTime(interaction.occurredAt)}
        </span>
      </Link>
    </li>
  )
}

function describe({ summary, lastText, lastSender }: RecentInteraction) {
  return summary ?? `${lastSender === 'Me' ? 'Eu: ' : ''}${lastText ?? ''}`
}
