import { useState, type ReactNode } from 'react'
import { ArrowDownIcon, ArrowUpIcon, ChevronRightIcon, MessagesSquareIcon } from 'lucide-react'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { StatusDots } from '@/components/StatusDots'
import { CustomFieldValueView } from '@/features/customFields/CustomFieldValueView'
import type { CustomField } from '@/features/customFields/types'
import { nextStage } from '@/features/stages/pipeline'
import type { Stage } from '@/features/stages/types'
import { tint } from '@/lib/colors'
import { formatRelativeDays } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { Contact } from './types'

type SortKey = 'name' | 'stage' | 'stageChangedAt'
type Sort = { key: SortKey; direction: 'asc' | 'desc' }

type ContactsTableProps = {
  contacts: Contact[]
  stages: Stage[]
  customFields: CustomField[]
  onOpenContact: (contact: Contact) => void
  onOpenInteractions: (contact: Contact) => void
  onMoveContact: (contact: Contact, stage: Stage) => void
}

export function ContactsTable({ contacts, stages, customFields, onOpenContact, onOpenInteractions, onMoveContact }: ContactsTableProps) {
  const [sort, setSort] = useState<Sort | null>(null)
  const stageById = new Map(stages.map((stage) => [stage.id, stage]))
  const sortedContacts = sort ? sortContacts(contacts, sort, stageById) : contacts

  function toggleSort(key: SortKey) {
    setSort((current) => {
      if (current?.key !== key) return { key, direction: 'asc' }
      return current.direction === 'asc' ? { key, direction: 'desc' } : null
    })
  }

  return (
    <div className="overflow-x-auto rounded-xl border border-neutral-200">
      <table className="w-full min-w-max border-collapse text-sm">
        <thead>
          <tr className="border-b border-neutral-200 bg-neutral-50/60 text-left text-xs font-medium text-neutral-500">
            <SortableHeader label="Contato" sortKey="name" sort={sort} onSort={toggleSort} className="pl-5" />
            <SortableHeader label="Status" sortKey="stage" sort={sort} onSort={toggleSort} />
            <Header>Interações</Header>
            <Header>Telefone</Header>
            <Header>E-mail</Header>
            <Header>Instagram</Header>
            {customFields.map((field) => (
              <Header key={field.id}>{field.label}</Header>
            ))}
            <SortableHeader label="Na etapa" sortKey="stageChangedAt" sort={sort} onSort={toggleSort} className="pr-5" />
          </tr>
        </thead>
        <tbody>
          {sortedContacts.map((contact) => (
            <ContactRow
              key={contact.id}
              contact={contact}
              stage={stageById.get(contact.stageId)}
              stages={stages}
              customFields={customFields}
              onOpen={() => onOpenContact(contact)}
              onOpenInteractions={() => onOpenInteractions(contact)}
              onMove={(stage) => onMoveContact(contact, stage)}
            />
          ))}
        </tbody>
      </table>
    </div>
  )
}

type ContactRowProps = {
  contact: Contact
  stage: Stage | undefined
  stages: Stage[]
  customFields: CustomField[]
  onOpen: () => void
  onOpenInteractions: () => void
  onMove: (stage: Stage) => void
}

function ContactRow({ contact, stage, stages, customFields, onOpen, onOpenInteractions, onMove }: ContactRowProps) {
  const color = stage?.color ?? '#a3a3a3'
  const next = nextStage(stages, contact.stageId)

  return (
    <tr
      onClick={onOpen}
      className="group cursor-pointer border-b border-white bg-(--row-bg) transition-colors last:border-b-0 hover:bg-(--row-bg-hover)"
      style={{ ['--row-bg' as string]: tint(color, 0.07), ['--row-bg-hover' as string]: tint(color, 0.13) }}
    >
      <td className="relative py-3 pr-4 pl-5">
        <span className="absolute inset-y-0 left-0 w-[3px]" style={{ backgroundColor: color }} aria-hidden />
        <div className="font-medium text-neutral-900">{contact.name}</div>
        {contact.company && <div className="text-xs text-neutral-500">{contact.company}</div>}
      </td>

      <td
        className="py-3 pr-4"
        onClick={(event) => {
          event.stopPropagation()
          if (next) onMove(next)
        }}
      >
        <div className="flex items-center gap-3">
          <StatusDots stages={stages} currentStageId={contact.stageId} onSelectStage={onMove} />
          <span className="text-xs font-medium text-neutral-600">{stage?.name}</span>
          {next && (
            <Tooltip>
              <TooltipTrigger asChild>
                <button
                  type="button"
                  aria-label={`Avançar para ${next.name}`}
                  className="flex size-6 items-center justify-center rounded-full text-neutral-400 opacity-0 transition-all group-hover:opacity-100 hover:bg-white hover:text-neutral-900 focus-visible:opacity-100"
                >
                  <ChevronRightIcon className="size-4" />
                </button>
              </TooltipTrigger>
              <TooltipContent>Avançar para {next.name}</TooltipContent>
            </Tooltip>
          )}
        </div>
      </td>

      <td className="py-3 pr-4">
        <button
          type="button"
          aria-label={`Interações com ${contact.name}: ${contact.interactionCount}`}
          onClick={(event) => {
            event.stopPropagation()
            onOpenInteractions()
          }}
          className="flex items-center gap-1.5 rounded-full px-2 py-1 text-xs text-neutral-500 tabular-nums transition-colors hover:bg-white hover:text-neutral-900"
        >
          <MessagesSquareIcon className="size-4" />
          {contact.interactionCount}
        </button>
      </td>

      <Cell>{contact.phone}</Cell>
      <Cell>{contact.email}</Cell>
      <Cell>
        {contact.instagram && (
          <a
            href={`https://instagram.com/${contact.instagram}`}
            target="_blank"
            rel="noreferrer"
            onClick={(event) => event.stopPropagation()}
            className="hover:underline"
          >
            @{contact.instagram}
          </a>
        )}
      </Cell>
      {customFields.map((field) => (
        <td key={field.id} className="py-3 pr-4 text-neutral-700">
          <CustomFieldValueView field={field} value={contact.customFields[field.key]} />
        </td>
      ))}
      <td className="py-3 pr-5 text-xs text-neutral-500">{formatRelativeDays(contact.stageChangedAt)}</td>
    </tr>
  )
}

function Header({ children, className }: { children: ReactNode; className?: string }) {
  return <th className={cn('py-2.5 pr-4 font-medium whitespace-nowrap', className)}>{children}</th>
}

type SortableHeaderProps = {
  label: string
  sortKey: SortKey
  sort: Sort | null
  onSort: (key: SortKey) => void
  className?: string
}

function SortableHeader({ label, sortKey, sort, onSort, className }: SortableHeaderProps) {
  const direction = sort?.key === sortKey ? sort.direction : null
  const Icon = direction === 'asc' ? ArrowUpIcon : ArrowDownIcon
  return (
    <th className={cn('py-2.5 pr-4 font-medium whitespace-nowrap', className)} aria-sort={direction ? (direction === 'asc' ? 'ascending' : 'descending') : undefined}>
      <button type="button" onClick={() => onSort(sortKey)} className={cn('inline-flex items-center gap-1 hover:text-neutral-900', direction && 'text-neutral-900')}>
        {label}
        {direction && <Icon className="size-3" />}
      </button>
    </th>
  )
}

function Cell({ children }: { children: ReactNode }) {
  return <td className="py-3 pr-4 whitespace-nowrap text-neutral-700">{children || <span className="text-neutral-300">—</span>}</td>
}

const collator = new Intl.Collator('pt-BR', { sensitivity: 'base' })

function sortContacts(contacts: Contact[], sort: Sort, stageById: Map<number, Stage>) {
  const direction = sort.direction === 'asc' ? 1 : -1
  return [...contacts].sort((a, b) => {
    const byName = collator.compare(a.name, b.name)
    switch (sort.key) {
      case 'name':
        return byName * direction
      case 'stage':
        return ((stageById.get(a.stageId)?.order ?? 0) - (stageById.get(b.stageId)?.order ?? 0)) * direction || byName
      case 'stageChangedAt':
        return (Date.parse(a.stageChangedAt) - Date.parse(b.stageChangedAt)) * direction || byName
    }
  })
}
