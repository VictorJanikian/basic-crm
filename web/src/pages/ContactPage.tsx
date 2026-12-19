import { useLayoutEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { ArrowLeftIcon, PlusIcon, UserRoundPenIcon } from 'lucide-react'
import { StatusDots } from '@/components/StatusDots'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ContactFormDialog } from '@/features/contacts/ContactFormDialog'
import { useContacts } from '@/features/contacts/queries'
import type { Contact } from '@/features/contacts/types'
import { ContactTimeline } from '@/features/interactions/ContactTimeline'
import { InteractionDialog } from '@/features/interactions/InteractionDialog'
import { MoveStageDialog } from '@/features/interactions/MoveStageDialog'
import { useContactHistory } from '@/features/interactions/queries'
import type { Interaction } from '@/features/interactions/types'
import { useStageMove } from '@/features/interactions/useStageMove'
import { useProject } from '@/features/projects/queries'
import type { ProjectDetail } from '@/features/projects/types'
import { useProjectIdParam } from '@/features/projects/useProjectIdParam'
import { NotFoundState } from './NotFoundState'

export function ContactPage() {
  const projectId = useProjectIdParam()
  const contactId = Number(useParams().contactId)
  const { data: project, isLoading: projectLoading } = useProject(projectId)
  const { data: contacts, isLoading: contactsLoading } = useContacts(projectId)
  const contact = contacts?.find((candidate) => candidate.id === contactId)

  if (projectLoading || contactsLoading) {
    return (
      <div className="mx-auto grid max-w-3xl gap-6 px-10 py-10">
        <Skeleton className="h-8 w-64" />
        <Skeleton className="h-72" />
      </div>
    )
  }
  if (!project) return <NotFoundState />
  if (!contact) return <NotFoundState message="Contato não encontrado." />

  return <ContactHistoryView key={contact.id} project={project} contact={contact} />
}

type InteractionDialogState = { open: boolean; interaction: Interaction | null }

function ContactHistoryView({ project, contact }: { project: ProjectDetail; contact: Contact }) {
  const navigate = useNavigate()
  const { data: history } = useContactHistory(project.id, contact.id)
  const { stageMove, requestMove, closeMove } = useStageMove(project.id, project.stages)
  const [interactionDialog, setInteractionDialog] = useState<InteractionDialogState>({ open: false, interaction: null })
  const [editingContact, setEditingContact] = useState(false)
  const endRef = useRef<HTMLDivElement>(null)
  const itemCount = history ? history.interactions.length + history.transitions.length : 0

  useLayoutEffect(() => {
    if (itemCount > 0) endRef.current?.scrollIntoView({ block: 'end' })
  }, [itemCount])

  const stage = project.stages.find((candidate) => candidate.id === contact.stageId)
  const details = [contact.company, contact.phone, contact.email, contact.instagram && `@${contact.instagram}`].filter(Boolean)

  return (
    <div className="mx-auto max-w-3xl px-10 pb-10">
      <header className="sticky top-0 z-10 -mx-4 grid gap-3 border-b border-neutral-100 bg-white px-4 pt-8 pb-4">
        <Link to={`/projects/${project.id}`} className="inline-flex items-center gap-1.5 justify-self-start text-sm text-neutral-500 transition-colors hover:text-neutral-900">
          <ArrowLeftIcon className="size-4" /> {project.name}
        </Link>
        <div className="flex items-start justify-between gap-6">
          <div className="grid min-w-0 gap-1">
            <h1 className="truncate text-2xl font-semibold tracking-tight">{contact.name}</h1>
            {details.length > 0 && <p className="truncate text-sm text-neutral-500">{details.join(' · ')}</p>}
          </div>
          <div className="flex shrink-0 gap-2">
            <Button variant="outline" onClick={() => setEditingContact(true)}>
              <UserRoundPenIcon /> Editar contato
            </Button>
            <Button onClick={() => setInteractionDialog({ open: true, interaction: null })}>
              <PlusIcon /> Nova interação
            </Button>
          </div>
        </div>
        <div className="flex items-center gap-3">
          <StatusDots stages={project.stages} currentStageId={contact.stageId} onSelectStage={(target) => requestMove(contact, target)} />
          <span className="text-xs font-medium text-neutral-600">{stage?.name}</span>
        </div>
      </header>

      <div className="pt-2">
        {history ? (
          <ContactTimeline
            history={history}
            stages={project.stages}
            onEditInteraction={(interaction) => setInteractionDialog({ open: true, interaction })}
          />
        ) : (
          <Skeleton className="mt-6 h-64" />
        )}
        <div ref={endRef} className="h-6" />
      </div>

      <MoveStageDialog projectId={project.id} move={stageMove} onClose={closeMove} />
      <InteractionDialog
        contact={contact}
        interaction={interactionDialog.interaction}
        open={interactionDialog.open}
        onClose={() => setInteractionDialog((current) => ({ ...current, open: false }))}
      />
      <ContactFormDialog
        projectId={project.id}
        stages={project.stages}
        customFields={[...project.customFields].sort((a, b) => a.order - b.order)}
        contact={contact}
        open={editingContact}
        onOpenChange={setEditingContact}
        onDeleted={() => navigate(`/projects/${project.id}`)}
      />
    </div>
  )
}
