import { useEffect, useState, type ClipboardEvent, type FormEvent, type ReactNode } from 'react'
import { ClipboardPasteIcon, SparklesIcon } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { DialogFooter } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Textarea } from '@/components/ui/textarea'
import { useMyNames, useUpdateMyNames } from '@/features/settings/queries'
import { toDateTimeInput } from '@/lib/format'
import { BubbleEditor } from './BubbleEditor'
import { ChannelIcon } from './ChannelIcon'
import { assignByName, createDraft, toMessageInputs, type MessageDraft } from './drafts'
import { SenderPicker } from './SenderPicker'
import { usePreviewConversation } from './queries'
import { channelLabels, type Interaction, type InteractionChannel, type InteractionInput } from './types'

type InteractionFormProps = {
  contactName: string
  interaction: Interaction | null
  submitLabel: string
  pending: boolean
  secondaryActions?: ReactNode
  onSubmit: (input: InteractionInput) => void
  onDirtyChange: (dirty: boolean) => void
}

const channels = Object.keys(channelLabels) as InteractionChannel[]

export function InteractionForm({
  contactName,
  interaction,
  submitLabel,
  pending,
  secondaryActions,
  onSubmit,
  onDirtyChange,
}: InteractionFormProps) {
  const [channel, setChannel] = useState<InteractionChannel>(interaction?.channel ?? 'WhatsApp')
  const [occurredAt, setOccurredAt] = useState(toDateTimeInput(interaction?.occurredAt ?? null))
  const [summary, setSummary] = useState(interaction?.summary ?? '')
  const [text, setText] = useState(interaction?.rawText ?? '')
  const [drafts, setDrafts] = useState<MessageDraft[]>(() => interaction?.messages.map(createDraft) ?? [])
  const [senderNames, setSenderNames] = useState<string[]>([])
  const [editingId, setEditingId] = useState<string | null>(null)
  const [dirty, setDirty] = useState(false)
  const preview = usePreviewConversation()
  const { data: myNames = [] } = useMyNames()
  const updateMyNames = useUpdateMyNames()

  useEffect(() => onDirtyChange(dirty), [dirty, onDirtyChange])

  const unassignedCount = drafts.filter((draft) => draft.sender === null).length
  const hasDrafts = drafts.length > 0
  const hasContent = hasDrafts || text.trim() !== '' || summary.trim() !== ''
  const canSubmit = hasContent && unassignedCount === 0 && editingId === null && !pending && !preview.isPending

  function change<T>(setter: (value: T) => void) {
    return (value: T) => {
      setter(value)
      setDirty(true)
    }
  }

  function organize(conversation: string) {
    setText(conversation)
    setDirty(true)
    preview.mutate(conversation, {
      onSuccess: (result) => {
        if (result.messages.length === 0) {
          toast.info('Não encontrei mensagens nesse texto.')
          return
        }
        setDrafts(result.messages.map(createDraft))
        setSenderNames(result.senderNames)
        if (result.suggestedChannel) setChannel(result.suggestedChannel)
      },
    })
  }

  function handlePaste(event: ClipboardEvent) {
    const pasted = event.clipboardData.getData('text/plain')
    if (text.trim() !== '' || pasted.trim() === '') return
    event.preventDefault()
    organize(pasted)
  }

  function pickMyName(myName: string | null) {
    change(setDrafts)(assignByName(drafts, myName))
    const otherConversations = myNames.filter((name) => !senderNames.includes(name))
    updateMyNames.mutate(myName === null ? otherConversations : [...otherConversations, myName])
  }

  function startOver() {
    setDrafts([])
    setSenderNames([])
    setEditingId(null)
    setText('')
  }

  function submit(messages: MessageDraft[]) {
    const dateChanged = occurredAt !== toDateTimeInput(interaction?.occurredAt ?? null)
    onSubmit({
      channel,
      occurredAt: dateChanged ? occurredAt || null : (interaction?.occurredAt ?? null),
      summary,
      rawText: text.trim() || null,
      messages: toMessageInputs(messages),
    })
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (canSubmit) submit(drafts)
  }

  return (
    <form onSubmit={handleSubmit} className="flex min-h-0 flex-1 flex-col gap-4">
      <div className="-mx-4 grid min-h-0 flex-1 content-start gap-5 overflow-y-auto px-4 pb-1">
        {hasDrafts ? (
          <section className="grid gap-3" aria-label="Conversa">
            {senderNames.length > 0 && (
              <SenderPicker names={senderNames} myName={findMyName(drafts)} assigned={unassignedCount === 0} onPick={pickMyName} />
            )}
            <div className="flex items-center justify-between gap-3 text-xs text-neutral-500">
              <span>Clique num balão para trocar o lado. Shift+clique marca um trecho; ← e → marcam e avançam.</span>
              {interaction === null && (
                <Button type="button" variant="ghost" size="xs" onClick={startOver}>
                  Colar outra
                </Button>
              )}
            </div>
            <BubbleEditor
              drafts={drafts}
              contactName={contactName}
              canTurnTimeIntoMessage={channel === 'Instagram'}
              editingId={editingId}
              onEditingChange={setEditingId}
              onChange={change(setDrafts)}
            />
          </section>
        ) : interaction?.rawText ? (
          <section className="grid gap-2" aria-label="Conversa">
            <p className="max-h-72 overflow-y-auto rounded-xl bg-neutral-50 p-3 text-sm whitespace-pre-wrap text-neutral-700">{interaction.rawText}</p>
            <Button type="button" variant="outline" size="sm" className="justify-self-start" disabled={preview.isPending} onClick={() => organize(interaction.rawText!)}>
              <SparklesIcon /> Organizar em balões
            </Button>
          </section>
        ) : (
          <section className="grid gap-2">
            <Label htmlFor="conversation-text" className="text-neutral-600">
              <ClipboardPasteIcon className="size-4" /> Conversa
            </Label>
            <Textarea
              id="conversation-text"
              autoFocus
              value={text}
              onChange={(event) => change(setText)(event.target.value)}
              onPaste={handlePaste}
              disabled={preview.isPending}
              rows={7}
              placeholder="Cole aqui (Ctrl+V) a conversa do WhatsApp ou do Instagram"
            />
            {text.trim() !== '' && (
              <Button type="button" variant="outline" size="sm" className="justify-self-start" disabled={preview.isPending} onClick={() => organize(text)}>
                <SparklesIcon /> Organizar em balões
              </Button>
            )}
          </section>
        )}

        <div className="grid gap-4 sm:grid-cols-2">
          <div className="grid gap-1.5">
            <Label htmlFor="interaction-channel" className="text-neutral-600">
              Canal
            </Label>
            <Select value={channel} onValueChange={(value) => change(setChannel)(value as InteractionChannel)}>
              <SelectTrigger id="interaction-channel" className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {channels.map((option) => (
                  <SelectItem key={option} value={option}>
                    <ChannelIcon channel={option} className="text-neutral-500" />
                    {channelLabels[option]}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <div className="grid gap-1.5">
            <Label htmlFor="interaction-date" className="text-neutral-600">
              Quando
            </Label>
            <Input
              id="interaction-date"
              type="datetime-local"
              value={occurredAt}
              onChange={(event) => change(setOccurredAt)(event.target.value)}
              title="Em branco, usa a data da conversa ou a de agora"
            />
          </div>
          <div className="grid gap-1.5 sm:col-span-2">
            <Label htmlFor="interaction-summary" className="text-neutral-600">
              Resumo (opcional)
            </Label>
            <Input id="interaction-summary" value={summary} onChange={(event) => change(setSummary)(event.target.value)} maxLength={1000} />
          </div>
        </div>
      </div>

      <DialogFooter className="items-center sm:justify-between">
        <div className="flex items-center gap-2 text-xs text-neutral-500">
          {editingId !== null ? (
            'Termine de editar a mensagem para salvar.'
          ) : unassignedCount > 0 ? (
            <>
              <span>{unassignedCount === 1 ? 'Falta marcar 1 balão.' : `Falta marcar ${unassignedCount} balões.`}</span>
              {interaction === null && (
                <Button type="button" variant="link" size="xs" disabled={pending} onClick={() => submit([])}>
                  Salvar só o texto
                </Button>
              )}
            </>
          ) : null}
        </div>
        <div className="flex gap-2">
          {secondaryActions}
          <Button type="submit" disabled={!canSubmit}>
            {submitLabel}
          </Button>
        </div>
      </DialogFooter>
    </form>
  )
}

function findMyName(drafts: MessageDraft[]) {
  return drafts.find((draft) => draft.sender === 'Me' && draft.senderName !== null)?.senderName ?? null
}
