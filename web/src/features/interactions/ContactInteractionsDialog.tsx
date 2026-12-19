import { useState } from 'react'
import { ArrowLeftIcon, PlusIcon, Trash2Icon } from 'lucide-react'
import { toast } from 'sonner'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Dialog, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Skeleton } from '@/components/ui/skeleton'
import type { Contact } from '@/features/contacts/types'
import { formatWallClock } from '@/lib/format'
import { ChannelIcon } from './ChannelIcon'
import { InteractionDialogContent } from './InteractionDialogContent'
import { InteractionForm } from './InteractionForm'
import { useDeleteInteraction, useInteractions, useSaveInteraction } from './queries'
import { channelLabels, type Interaction } from './types'

type ContactInteractionsDialogProps = { projectId: number; contact: Contact | null; onClose: () => void }

export function ContactInteractionsDialog({ projectId, contact, onClose }: ContactInteractionsDialogProps) {
  const [dirty, setDirty] = useState(false)

  return (
    <Dialog open={contact !== null} onOpenChange={(open) => !open && onClose()}>
      <InteractionDialogContent dirty={dirty}>
        {contact && <ContactInteractions key={contact.id} projectId={projectId} contact={contact} onDirtyChange={setDirty} />}
      </InteractionDialogContent>
    </Dialog>
  )
}

type View = { mode: 'list' } | { mode: 'form'; interaction: Interaction | null }

type ContactInteractionsProps = { projectId: number; contact: Contact; onDirtyChange: (dirty: boolean) => void }

function ContactInteractions({ projectId, contact, onDirtyChange }: ContactInteractionsProps) {
  const { data: interactions = [], isLoading } = useInteractions(projectId, contact.id)
  const saveInteraction = useSaveInteraction(projectId, contact.id)
  const deleteInteraction = useDeleteInteraction(projectId, contact.id)
  const [view, setView] = useState<View>({ mode: 'list' })
  const [confirmingDelete, setConfirmingDelete] = useState(false)

  function backToList() {
    onDirtyChange(false)
    setView({ mode: 'list' })
  }

  if (view.mode === 'form') {
    const { interaction } = view
    return (
      <>
        <DialogHeader className="flex-row items-center">
          <Button variant="ghost" size="icon-sm" aria-label="Voltar para as interações" onClick={backToList}>
            <ArrowLeftIcon />
          </Button>
          <DialogTitle>{interaction ? 'Editar interação' : 'Nova interação'}</DialogTitle>
        </DialogHeader>
        <InteractionForm
          contactName={contact.name}
          interaction={interaction}
          submitLabel="Salvar"
          pending={saveInteraction.isPending}
          onDirtyChange={onDirtyChange}
          onSubmit={(input) =>
            saveInteraction.mutate(
              { interactionId: interaction?.id ?? null, input },
              {
                onSuccess: () => {
                  toast.success('Interação salva')
                  backToList()
                },
              },
            )
          }
          secondaryActions={
            interaction && (
              <Button type="button" variant="ghost" className="text-red-600 hover:bg-red-50 hover:text-red-700" onClick={() => setConfirmingDelete(true)}>
                <Trash2Icon /> Excluir
              </Button>
            )
          }
        />
        {interaction && (
          <AlertDialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
            <AlertDialogContent>
              <AlertDialogHeader>
                <AlertDialogTitle>Excluir esta interação?</AlertDialogTitle>
                <AlertDialogDescription>A conversa será apagada. O status do contato não muda. Essa ação não pode ser desfeita.</AlertDialogDescription>
              </AlertDialogHeader>
              <AlertDialogFooter>
                <AlertDialogCancel>Cancelar</AlertDialogCancel>
                <AlertDialogAction
                  variant="destructive"
                  disabled={deleteInteraction.isPending}
                  onClick={() => deleteInteraction.mutate(interaction.id, { onSuccess: backToList })}
                >
                  Excluir interação
                </AlertDialogAction>
              </AlertDialogFooter>
            </AlertDialogContent>
          </AlertDialog>
        )}
      </>
    )
  }

  return (
    <>
      <DialogHeader>
        <DialogTitle>Interações com {contact.name}</DialogTitle>
      </DialogHeader>
      <div className="-mx-4 min-h-0 overflow-y-auto px-4">
        {isLoading ? (
          <Skeleton className="h-24" />
        ) : interactions.length === 0 ? (
          <p className="rounded-xl border border-dashed border-neutral-200 px-6 py-10 text-center text-sm text-neutral-500">
            Nenhuma interação registrada ainda.
          </p>
        ) : (
          <ul className="grid gap-2">
            {interactions.map((interaction) => (
              <li key={interaction.id}>
                <button
                  type="button"
                  onClick={() => setView({ mode: 'form', interaction })}
                  className="flex w-full items-start gap-3 rounded-xl border border-neutral-200 px-4 py-3 text-left transition-colors hover:bg-neutral-50 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
                >
                  <ChannelIcon channel={interaction.channel} className="mt-0.5 size-4 shrink-0 text-neutral-500" />
                  <span className="grid min-w-0 flex-1 gap-0.5">
                    <span className="flex justify-between gap-3 text-xs text-neutral-500">
                      <span>{channelLabels[interaction.channel]}</span>
                      <span>{formatWallClock(interaction.occurredAt)}</span>
                    </span>
                    <span className="truncate text-sm text-neutral-800">{describe(interaction)}</span>
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>
      <Button variant="outline" className="self-start" onClick={() => setView({ mode: 'form', interaction: null })}>
        <PlusIcon /> Nova interação
      </Button>
    </>
  )
}

function describe({ summary, messages, rawText }: Interaction) {
  return summary ?? messages.at(-1)?.text ?? rawText ?? ''
}
