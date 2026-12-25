import { useState } from 'react'
import { NavLink } from 'react-router'
import { ArchiveIcon, BotIcon, ChevronRightIcon, PlusIcon, SettingsIcon, SparklesIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { CreateProjectDialog } from '@/features/projects/CreateProjectDialog'
import { useProjects } from '@/features/projects/queries'
import type { ProjectSummary } from '@/features/projects/types'
import { cn } from '@/lib/utils'

type AppSidebarProps = {
  assistantOpen: boolean
  onToggleAssistant: () => void
}

const footerLinkClass =
  'flex w-full items-center gap-2 rounded-lg px-2.5 py-1.5 text-sm text-neutral-500 transition-colors hover:bg-neutral-50 hover:text-neutral-900 [&_svg]:size-4'
const footerLinkActiveClass = 'bg-neutral-100 font-medium text-neutral-900 hover:bg-neutral-100'

export function AppSidebar({ assistantOpen, onToggleAssistant }: AppSidebarProps) {
  const { data: projects, isLoading } = useProjects()
  const [creating, setCreating] = useState(false)
  const [showArchived, setShowArchived] = useState(false)

  const activeProjects = projects?.filter((project) => !project.isArchived) ?? []
  const archivedProjects = projects?.filter((project) => project.isArchived) ?? []

  return (
    <aside className="flex h-svh w-64 shrink-0 flex-col border-r border-neutral-100 bg-white">
      <div className="flex h-16 items-center gap-2.5 px-5">
        <div className="flex size-7 items-center justify-center rounded-lg bg-neutral-900 text-xs font-semibold text-white">B</div>
        <span className="text-[15px] font-semibold tracking-tight text-neutral-900">Basic CRM</span>
      </div>

      <div className="flex items-center justify-between px-5 pt-4 pb-2">
        <span className="text-xs font-medium tracking-wide text-neutral-400 uppercase">Projetos</span>
        <Button variant="ghost" size="icon-xs" aria-label="Novo projeto" onClick={() => setCreating(true)}>
          <PlusIcon />
        </Button>
      </div>

      <nav className="flex-1 overflow-y-auto px-3 pb-4">
        {isLoading && (
          <div className="grid gap-2 px-2 pt-1">
            <Skeleton className="h-7" />
            <Skeleton className="h-7" />
          </div>
        )}

        {!isLoading && activeProjects.length === 0 && (
          <button
            onClick={() => setCreating(true)}
            className="mx-2 mt-1 w-[calc(100%-1rem)] rounded-lg border border-dashed border-neutral-200 px-3 py-4 text-left text-sm text-neutral-500 transition-colors hover:border-neutral-300 hover:text-neutral-700"
          >
            Crie seu primeiro projeto
          </button>
        )}

        <ul className="grid gap-0.5">
          {activeProjects.map((project) => (
            <ProjectLink key={project.id} project={project} />
          ))}
        </ul>

        {archivedProjects.length > 0 && (
          <div className="mt-6">
            <button
              onClick={() => setShowArchived((value) => !value)}
              className="flex w-full items-center gap-1.5 px-2 py-1 text-xs font-medium text-neutral-400 transition-colors hover:text-neutral-600"
            >
              <ChevronRightIcon className={cn('size-3.5 transition-transform', showArchived && 'rotate-90')} />
              <ArchiveIcon className="size-3.5" />
              Arquivados ({archivedProjects.length})
            </button>
            {showArchived && (
              <ul className="mt-1 grid gap-0.5 opacity-70">
                {archivedProjects.map((project) => (
                  <ProjectLink key={project.id} project={project} />
                ))}
              </ul>
            )}
          </div>
        )}
      </nav>

      <div className="grid gap-0.5 border-t border-neutral-100 p-3">
        <button onClick={onToggleAssistant} aria-pressed={assistantOpen} className={cn(footerLinkClass, assistantOpen && footerLinkActiveClass)}>
          <SparklesIcon /> Assistente
        </button>
        <NavLink to="/agents" className={({ isActive }) => cn(footerLinkClass, isActive && footerLinkActiveClass)}>
          <BotIcon /> Agentes
        </NavLink>
        <NavLink to="/settings" className={({ isActive }) => cn(footerLinkClass, isActive && footerLinkActiveClass)}>
          <SettingsIcon /> Configurações
        </NavLink>
      </div>

      <CreateProjectDialog open={creating} onOpenChange={setCreating} />
    </aside>
  )
}

function ProjectLink({ project }: { project: ProjectSummary }) {
  return (
    <li>
      <NavLink
        to={`/projects/${project.id}`}
        className={({ isActive }) =>
          cn(
            'group flex items-center gap-2.5 rounded-lg px-2 py-1.5 text-sm text-neutral-600 transition-colors hover:bg-neutral-50 hover:text-neutral-900',
            isActive && 'bg-neutral-100 font-medium text-neutral-900 hover:bg-neutral-100',
          )
        }
      >
        <span className="size-2 shrink-0 rounded-full" style={{ backgroundColor: project.color }} />
        <span className="flex-1 truncate">{project.name}</span>
        <span className="text-xs text-neutral-400 tabular-nums">{project.contactCount}</span>
      </NavLink>
    </li>
  )
}
