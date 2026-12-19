import { useState, type KeyboardEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import { toDateTimeInput } from '@/lib/format'
import type { MessageDraft } from './drafts'

type BubbleTextEditorProps = {
  draft: MessageDraft
  onSave: (changes: { text: string; sentAt: string | null }) => void
  onSplit: (firstText: string, secondText: string) => void
  onCancel: () => void
}

export function BubbleTextEditor({ draft, onSave, onSplit, onCancel }: BubbleTextEditorProps) {
  const [text, setText] = useState(draft.text)
  const [sentAt, setSentAt] = useState(toDateTimeInput(draft.sentAt))
  const [cursor, setCursor] = useState(0)
  const parts = [text.slice(0, cursor).trim(), text.slice(cursor).trim()] as const
  const canSplit = parts.every(Boolean)

  function save() {
    if (!text.trim()) return
    const timeChanged = sentAt !== toDateTimeInput(draft.sentAt)
    onSave({ text: text.trim(), sentAt: timeChanged ? sentAt || null : draft.sentAt })
  }

  function handleKeyDown(event: KeyboardEvent) {
    if (event.key === 'Escape') onCancel()
    else if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) save()
    else return
    event.preventDefault()
  }

  return (
    <div className="grid gap-2 rounded-xl border border-neutral-200 bg-white p-3" onKeyDown={handleKeyDown}>
      <Textarea
        autoFocus
        value={text}
        onChange={(event) => setText(event.target.value)}
        onSelect={(event) => setCursor(event.currentTarget.selectionStart)}
        rows={Math.min(8, Math.max(2, text.split('\n').length))}
        aria-label="Texto da mensagem"
      />
      <div className="flex flex-wrap items-center gap-2">
        <Input type="datetime-local" value={sentAt} onChange={(event) => setSentAt(event.target.value)} className="w-52" aria-label="Horário da mensagem" />
        <Button
          type="button"
          variant="ghost"
          size="sm"
          disabled={!canSplit}
          title="Posicione o cursor no ponto em que a mensagem deve ser dividida"
          onClick={() => onSplit(...parts)}
        >
          Dividir no cursor
        </Button>
        <div className="ml-auto flex gap-2">
          <Button type="button" variant="ghost" size="sm" onClick={onCancel}>
            Cancelar
          </Button>
          <Button type="button" size="sm" disabled={!text.trim()} onClick={save}>
            Aplicar
          </Button>
        </div>
      </div>
    </div>
  )
}
