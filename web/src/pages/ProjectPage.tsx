import { Link } from 'react-router'
import { ArchiveIcon, SettingsIcon, UsersIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useProject } from '@/features/projects/queries'
import { useProjectIdParam } from '@/features/projects/useProjectIdParam'
import type { Stage } from '@/features/stages/types'
import { tint } from '@/lib/colors'
import { NotFoundState } from './NotFoundState'

export function ProjectPage() {
  const projectId = useProjectIdParam()
  const { data: project, isLoading, isError } = useProject(projectId)

  if (isLoading) return <PageSkeleton />
  if (isError || !project) return <NotFoundState />

  const normalStages = project.stages.filter((stage) => !stage.isExit)
  const exitStages = project.stages.filter((stage) => stage.isExit)

  return (
    <div className="mx-auto max-w-6xl px-10 py-10">
      <header className="flex items-start justify-between gap-6">
        <div className="grid gap-1.5">
          <div className="flex items-center gap-3">
            <span className="size-3 rounded-full" style={{ backgroundColor: project.color }} />
            <h1 className="text-2xl font-semibold tracking-tight">{project.name}</h1>
            {project.isArchived && (
              <span className="flex items-center gap-1 rounded-full bg-neutral-100 px-2 py-0.5 text-xs font-medium text-neutral-500">
                <ArchiveIcon className="size-3" /> Arquivado
              </span>
            )}
          </div>
          <p className="text-sm text-neutral-500">
            {project.contactCount === 1 ? '1 contato' : `${project.contactCount} contatos`}
          </p>
        </div>
        <Button variant="outline" asChild>
          <Link to={`/projects/${project.id}/settings`}>
            <SettingsIcon /> Configurar
          </Link>
        </Button>
      </header>

      <section className="mt-10">
        <h2 className="mb-3 text-xs font-medium tracking-wide text-neutral-400 uppercase">Funil</h2>
        <div className="flex flex-wrap items-stretch gap-3">
          {normalStages.map((stage, index) => (
            <StageCard key={stage.id} stage={stage} position={index + 1} />
          ))}
          {exitStages.length > 0 && <div className="mx-1 w-px self-stretch bg-neutral-100" aria-hidden />}
          {exitStages.map((stage) => (
            <StageCard key={stage.id} stage={stage} />
          ))}
        </div>
      </section>

      <section className="mt-10">
        <div className="flex flex-col items-center justify-center gap-3 rounded-2xl border border-dashed border-neutral-200 px-6 py-16 text-center">
          <div className="flex size-10 items-center justify-center rounded-xl bg-neutral-50 text-neutral-400">
            <UsersIcon className="size-5" />
          </div>
          <div className="grid gap-1">
            <p className="text-sm font-medium text-neutral-700">Nenhum contato ainda</p>
            <p className="text-sm text-neutral-400">A lista de contatos deste projeto vai aparecer aqui.</p>
          </div>
        </div>
      </section>
    </div>
  )
}

function StageCard({ stage, position }: { stage: Stage; position?: number }) {
  return (
    <div
      className="min-w-36 flex-1 rounded-xl border px-4 py-3"
      style={{ borderColor: tint(stage.color, 0.25), backgroundColor: tint(stage.color, 0.05) }}
    >
      <div className="flex items-center gap-2 text-xs font-medium text-neutral-500">
        <span className="size-2 rounded-full" style={{ backgroundColor: stage.color }} />
        {position ? `Etapa ${position}` : 'Saída'}
      </div>
      <div className="mt-1.5 truncate text-sm font-medium text-neutral-900">{stage.name}</div>
      <div className="mt-0.5 text-2xl font-semibold tracking-tight tabular-nums">{stage.contactCount}</div>
    </div>
  )
}

function PageSkeleton() {
  return (
    <div className="mx-auto grid max-w-6xl gap-8 px-10 py-10">
      <Skeleton className="h-8 w-56" />
      <div className="flex gap-3">
        {[1, 2, 3, 4].map((key) => (
          <Skeleton key={key} className="h-24 flex-1" />
        ))}
      </div>
    </div>
  )
}
