import { useRef, useState, type KeyboardEvent, type MouseEvent } from 'react'
import { ArrowUpToLineIcon, EllipsisIcon, MessageSquarePlusIcon, PencilIcon, Trash2Icon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'
import { formatWallClock } from '@/lib/format'
import { cn } from '@/lib/utils'
import { BubbleTextEditor } from './BubbleTextEditor'
import {
  assignRange,
  createDraft,
  insertAfter,
  joinWithPrevious,
  oppositeSender,
  removeDraft,
  splitDraft,
  turnTimeIntoMessage,
  updateDraft,
  type MessageDraft,
} from './drafts'
import type { MessageSender } from './types'

type BubbleEditorProps = {
  drafts: MessageDraft[]
  contactName: string
  canTurnTimeIntoMessage: boolean
  editingId: string | null
  onEditingChange: (id: string | null) => void
  onChange: (drafts: MessageDraft[]) => void
}

export function BubbleEditor({
  drafts,
  contactName,
  canTurnTimeIntoMessage,
  editingId,
  onEditingChange,
  onChange,
}: BubbleEditorProps) {
  const [anchorId, setAnchorId] = useState<string | null>(null)
  const bubbleRefs = useRef(new Map<string, HTMLButtonElement>())

  function focusBubble(index: number) {
    const draft = drafts[index]
    if (draft) bubbleRefs.current.get(draft.id)?.focus()
  }

  function assign(index: number, sender: MessageSender) {
    onChange(assignRange(drafts, index, index, sender))
    setAnchorId(drafts[index].id)
  }

  function handleClick(event: MouseEvent, index: number) {
    const anchorIndex = drafts.findIndex((draft) => draft.id === anchorId)
    if (event.shiftKey && anchorIndex >= 0) onChange(assignRange(drafts, anchorIndex, index, drafts[anchorIndex].sender))
    else assign(index, oppositeSender(drafts[index].sender))
  }

  function handleKeyDown(event: KeyboardEvent, index: number) {
    switch (event.key) {
      case 'ArrowLeft':
        assign(index, 'Contact')
        focusBubble(index + 1)
        break
      case 'ArrowRight':
        assign(index, 'Me')
        focusBubble(index + 1)
        break
      case 'ArrowUp':
        focusBubble(index - 1)
        break
      case 'ArrowDown':
        focusBubble(index + 1)
        break
      default:
        return
    }
    event.preventDefault()
  }

  function insertBelow(index: number) {
    const draft = createDraft({ sender: oppositeSender(drafts[index].sender), sentAt: drafts[index].sentAt, text: '' })
    onChange(insertAfter(drafts, index, draft))
    onEditingChange(draft.id)
  }

  function cancelEditing(draft: MessageDraft) {
    if (draft.text === '') onChange(removeDraft(drafts, draft.id))
    onEditingChange(null)
  }

  return (
    <div className="grid gap-1.5">
      <div className="flex justify-between text-xs font-medium text-neutral-400">
        <span className="truncate">{contactName}</span>
        <span>Eu</span>
      </div>
      <ol className="grid gap-1.5">
        {drafts.map((draft, index) => (
          <li key={draft.id} className="grid gap-1.5">
            {draft.sentAt && draft.sentAt !== drafts[index - 1]?.sentAt && (
              <div className="flex items-center justify-center gap-2 pt-2 text-[11px] text-neutral-400">
                {formatWallClock(draft.sentAt)}
                {canTurnTimeIntoMessage && (
                  <button
                    type="button"
                    className="rounded px-1 underline-offset-2 hover:text-neutral-700 hover:underline"
                    title={`Alguém respondeu "${draft.sentAt.slice(11, 16)}" nesta conversa`}
                    onClick={() => onChange(turnTimeIntoMessage(drafts, index))}
                  >
                    era uma mensagem
                  </button>
                )}
              </div>
            )}

            {editingId === draft.id ? (
              <BubbleTextEditor
                draft={draft}
                onSave={(changes) => {
                  onChange(updateDraft(drafts, draft.id, changes))
                  onEditingChange(null)
                }}
                onSplit={(first, second) => {
                  onChange(splitDraft(drafts, index, first, second))
                  onEditingChange(null)
                }}
                onCancel={() => cancelEditing(draft)}
              />
            ) : (
              <div className={cn('group flex items-center gap-1', bubbleAlignment(draft.sender))}>
                <button
                  type="button"
                  ref={(element) => {
                    if (element) bubbleRefs.current.set(draft.id, element)
                    return () => {
                      bubbleRefs.current.delete(draft.id)
                    }
                  }}
                  onClick={(event) => handleClick(event, index)}
                  onKeyDown={(event) => handleKeyDown(event, index)}
                  aria-label={`${senderLabel(draft.sender, contactName)}: ${draft.text}`}
                  className={cn(
                    'max-w-[75%] rounded-2xl px-3 py-2 text-left text-sm break-words whitespace-pre-wrap transition-colors select-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
                    bubbleColors(draft.sender),
                  )}
                >
                  {draft.text}
                </button>
                <BubbleActions
                  canJoin={index > 0}
                  onEdit={() => onEditingChange(draft.id)}
                  onJoin={() => onChange(joinWithPrevious(drafts, index))}
                  onInsert={() => insertBelow(index)}
                  onRemove={() => onChange(removeDraft(drafts, draft.id))}
                />
              </div>
            )}
          </li>
        ))}
      </ol>
    </div>
  )
}

type BubbleActionsProps = {
  canJoin: boolean
  onEdit: () => void
  onJoin: () => void
  onInsert: () => void
  onRemove: () => void
}

function BubbleActions({ canJoin, onEdit, onJoin, onInsert, onRemove }: BubbleActionsProps) {
  return (
    // Um menu modal prende o foco enquanto fecha e o tiraria do campo de edição recém-aberto.
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          size="icon-xs"
          aria-label="Opções da mensagem"
          className="text-neutral-400 opacity-0 group-focus-within:opacity-100 group-hover:opacity-100 aria-expanded:opacity-100"
        >
          <EllipsisIcon />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent className="w-56" onCloseAutoFocus={(event) => event.preventDefault()}>
        <DropdownMenuItem onSelect={onEdit}>
          <PencilIcon /> Editar ou dividir
        </DropdownMenuItem>
        {canJoin && (
          <DropdownMenuItem onSelect={onJoin}>
            <ArrowUpToLineIcon /> Juntar com a de cima
          </DropdownMenuItem>
        )}
        <DropdownMenuItem onSelect={onInsert}>
          <MessageSquarePlusIcon /> Inserir mensagem abaixo
        </DropdownMenuItem>
        <DropdownMenuItem variant="destructive" onSelect={onRemove}>
          <Trash2Icon /> Remover
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function bubbleAlignment(sender: MessageSender | null) {
  if (sender === 'Me') return 'flex-row-reverse'
  return sender === 'Contact' ? 'flex-row' : 'justify-center'
}

function bubbleColors(sender: MessageSender | null) {
  if (sender === 'Me') return 'rounded-br-md bg-neutral-900 text-white hover:bg-neutral-800'
  if (sender === 'Contact') return 'rounded-bl-md bg-neutral-100 text-neutral-900 hover:bg-neutral-200'
  return 'border border-dashed border-amber-300 bg-amber-50 text-neutral-800 hover:bg-amber-100'
}

function senderLabel(sender: MessageSender | null, contactName: string) {
  if (sender === 'Me') return 'Eu'
  return sender === 'Contact' ? contactName : 'Sem remetente'
}
