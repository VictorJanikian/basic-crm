import { useDeferredValue, useState } from 'react'
import { Link } from 'react-router'
import { ArchiveIcon, PlusIcon, SearchIcon, SettingsIcon, UsersIcon, XIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { ContactFormDialog } from '@/features/contacts/ContactFormDialog'
import { ContactsTable } from '@/features/contacts/ContactsTable'
import { useContacts, useMoveContactStage } from '@/features/contacts/queries'
import type { Contact } from '@/features/contacts/types'
import { ContactInteractionsDialog } from '@/features/interactions/ContactInteractionsDialog'
import { MoveStageDialog, type StageMove } from '@/features/interactions/MoveStageDialog'
import { useProject } from '@/features/projects/queries'
import { useProjectIdParam } from '@/features/projects/useProjectIdParam'
import { splitStages } from '@/features/stages/pipeline'
import type { Stage } from '@/features/stages/types'
import { tint } from '@/lib/colors'
import { cn } from '@/lib/utils'
import { NotFoundState } from './NotFoundState'

type ContactDialogState = { open: false } | { open: true; contact: Contact | null }

export function ProjectPage() {
  const projectId = useProjectIdParam()
  const { data: project, isLoading, isError } = useProject(projectId)
  const { data: contacts = [], isLoading: contactsLoading } = useContacts(projectId)
  const moveContact = useMoveContactStage(projectId)
  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const [stageFilter, setStageFilter] = useState<number | null>(null)
  const [dialog, setDialog] = useState<ContactDialogState>({ open: false })
  const [stageMove, setStageMove] = useState<StageMove | null>(null)
  const [interactionsOf, setInteractionsOf] = useState<Contact | null>(null)

  if (isLoading) return <PageSkeleton />
  if (isError || !project) return <NotFoundState />

  const { normalStages, exitStages } = splitStages(project.stages)
  const customFields = [...project.customFields].sort((a, b) => a.order - b.order)
  const visibleContacts = filterContacts(contacts, deferredSearch, stageFilter)
  const contactsByStage = countByStage(contacts)

  function handleMove(contact: Contact, to: Stage) {
    if (contact.stageId === to.id) return
    if (to.promptInteraction) {
      setStageMove({ contact, from: project?.stages.find((stage) => stage.id === contact.stageId), to })
    } else {
      moveContact.mutate({ contactId: contact.id, stageId: to.id })
    }
  }

  return (
    <div className="mx-auto max-w-[1400px] px-10 py-10">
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
          <p className="text-sm text-neutral-500">{contacts.length === 1 ? '1 contato' : `${contacts.length} contatos`}</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline" asChild>
            <Link to={`/projects/${project.id}/settings`}>
              <SettingsIcon /> Configurar
            </Link>
          </Button>
          <Button onClick={() => setDialog({ open: true, contact: null })}>
            <PlusIcon /> Novo contato
          </Button>
        </div>
      </header>

      <section className="mt-8 flex flex-wrap items-stretch gap-2.5" aria-label="Filtrar por etapa">
        {normalStages.map((stage, index) => (
          <StageFilterCard
            key={stage.id}
            stage={stage}
            label={`Etapa ${index + 1}`}
            count={contactsByStage.get(stage.id) ?? 0}
            selected={stageFilter === stage.id}
            dimmed={stageFilter !== null && stageFilter !== stage.id}
            onToggle={() => setStageFilter((current) => (current === stage.id ? null : stage.id))}
          />
        ))}
        {exitStages.length > 0 && <div className="mx-1 w-px self-stretch bg-neutral-100" aria-hidden />}
        {exitStages.map((stage) => (
          <StageFilterCard
            key={stage.id}
            stage={stage}
            label="Saída"
            count={contactsByStage.get(stage.id) ?? 0}
            selected={stageFilter === stage.id}
            dimmed={stageFilter !== null && stageFilter !== stage.id}
            onToggle={() => setStageFilter((current) => (current === stage.id ? null : stage.id))}
          />
        ))}
      </section>

      {contacts.length > 0 && (
        <div className="mt-8 mb-3 flex items-center gap-3">
          <div className="relative w-80">
            <SearchIcon className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-neutral-400" />
            <Input
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Buscar por nome, empresa, e-mail…"
              className="pl-9"
              aria-label="Buscar contatos"
            />
          </div>
          {stageFilter !== null && (
            <Button variant="ghost" size="sm" onClick={() => setStageFilter(null)} className="text-neutral-500">
              <XIcon /> Limpar filtro de etapa
            </Button>
          )}
          <span className="ml-auto text-xs text-neutral-400">
            {visibleContacts.length !== contacts.length && `${visibleContacts.length} de ${contacts.length} contatos`}
          </span>
        </div>
      )}

      {contactsLoading ? (
        <Skeleton className="mt-8 h-64" />
      ) : contacts.length === 0 ? (
        <EmptyContacts onCreate={() => setDialog({ open: true, contact: null })} />
      ) : visibleContacts.length === 0 ? (
        <p className="rounded-xl border border-dashed border-neutral-200 px-6 py-12 text-center text-sm text-neutral-500">
          Nenhum contato encontrado com esses filtros.
        </p>
      ) : (
        <ContactsTable
          contacts={visibleContacts}
          stages={project.stages}
          customFields={customFields}
          onOpenContact={(contact) => setDialog({ open: true, contact })}
          onOpenInteractions={setInteractionsOf}
          onMoveContact={handleMove}
        />
      )}

      <MoveStageDialog projectId={project.id} move={stageMove} onClose={() => setStageMove(null)} />
      <ContactInteractionsDialog projectId={project.id} contact={interactionsOf} onClose={() => setInteractionsOf(null)} />
      <ContactFormDialog
        projectId={project.id}
        stages={project.stages}
        customFields={customFields}
        contact={dialog.open ? dialog.contact : null}
        open={dialog.open}
        onOpenChange={(open) => !open && setDialog({ open: false })}
      />
    </div>
  )
}

type StageFilterCardProps = {
  stage: Stage
  label: string
  count: number
  selected: boolean
  dimmed: boolean
  onToggle: () => void
}

function StageFilterCard({ stage, label, count, selected, dimmed, onToggle }: StageFilterCardProps) {
  return (
    <button
      type="button"
      onClick={onToggle}
      aria-pressed={selected}
      className={cn(
        'min-w-36 flex-1 rounded-xl border px-4 py-2.5 text-left transition-all hover:shadow-sm focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
        dimmed && 'opacity-45 hover:opacity-80',
      )}
      style={{
        borderColor: selected ? stage.color : tint(stage.color, 0.25),
        backgroundColor: tint(stage.color, selected ? 0.12 : 0.05),
      }}
    >
      <div className="flex items-center justify-between gap-2">
        <span className="flex items-center gap-1.5 text-xs font-medium text-neutral-500">
          <span className="size-2 rounded-full" style={{ backgroundColor: stage.color }} />
          {label}
        </span>
        <span className="text-lg font-semibold tracking-tight text-neutral-900 tabular-nums">{count}</span>
      </div>
      <div className="mt-0.5 truncate text-sm font-medium text-neutral-800">{stage.name}</div>
    </button>
  )
}

function EmptyContacts({ onCreate }: { onCreate: () => void }) {
  return (
    <div className="mt-8 flex flex-col items-center justify-center gap-4 rounded-2xl border border-dashed border-neutral-200 px-6 py-16 text-center">
      <div className="flex size-10 items-center justify-center rounded-xl bg-neutral-50 text-neutral-400">
        <UsersIcon className="size-5" />
      </div>
      <div className="grid gap-1">
        <p className="text-sm font-medium text-neutral-700">Nenhum contato ainda</p>
        <p className="text-sm text-neutral-400">Adicione o primeiro contato deste projeto.</p>
      </div>
      <Button variant="outline" onClick={onCreate}>
        <PlusIcon /> Novo contato
      </Button>
    </div>
  )
}

function PageSkeleton() {
  return (
    <div className="mx-auto grid max-w-[1400px] gap-8 px-10 py-10">
      <Skeleton className="h-8 w-56" />
      <div className="flex gap-3">
        {[1, 2, 3, 4].map((key) => (
          <Skeleton key={key} className="h-16 flex-1" />
        ))}
      </div>
      <Skeleton className="h-64" />
    </div>
  )
}

function normalizeForSearch(text: string) {
  return text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
}

function filterContacts(contacts: Contact[], search: string, stageId: number | null) {
  const terms = normalizeForSearch(search.trim()).split(/\s+/).filter(Boolean)
  return contacts.filter((contact) => {
    if (stageId !== null && contact.stageId !== stageId) return false
    if (terms.length === 0) return true
    const haystack = normalizeForSearch(
      [contact.name, contact.company, contact.email, contact.phone, contact.instagram, contact.source, contact.notes,
        ...Object.values(contact.customFields).map(String)]
        .filter(Boolean)
        .join(' '),
    )
    return terms.every((term) => haystack.includes(term))
  })
}

function countByStage(contacts: Contact[]) {
  const counts = new Map<number, number>()
  for (const contact of contacts) counts.set(contact.stageId, (counts.get(contact.stageId) ?? 0) + 1)
  return counts
}
