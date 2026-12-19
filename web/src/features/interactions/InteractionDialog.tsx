import { useState } from 'react'
import { Trash2Icon } from 'lucide-react'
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
import type { Contact } from '@/features/contacts/types'
import { InteractionDialogContent } from './InteractionDialogContent'
import { InteractionForm } from './InteractionForm'
import { useDeleteInteraction, useSaveInteraction } from './queries'
import type { Interaction } from './types'

type InteractionDialogProps = {
  contact: Contact
  interaction: Interaction | null
  open: boolean
  onClose: () => void
}

export function InteractionDialog({ contact, interaction, open, onClose }: InteractionDialogProps) {
  const [dirty, setDirty] = useState(false)
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const saveInteraction = useSaveInteraction(contact.projectId, contact.id)
  const deleteInteraction = useDeleteInteraction(contact.projectId, contact.id)

  function handleDelete() {
    if (!interaction) return
    deleteInteraction.mutate(interaction.id, {
      onSuccess: () => {
        toast.success('Interação excluída')
        setConfirmingDelete(false)
        onClose()
      },
    })
  }

  return (
    <Dialog open={open} onOpenChange={(isOpen) => !isOpen && onClose()}>
      <InteractionDialogContent dirty={dirty}>
        <DialogHeader>
          <DialogTitle>{interaction ? 'Editar interação' : `Nova interação com ${contact.name}`}</DialogTitle>
        </DialogHeader>
        <InteractionForm
          contactName={contact.name}
          interaction={interaction}
          submitLabel="Salvar"
          pending={saveInteraction.isPending}
          onDirtyChange={setDirty}
          onSubmit={(input) =>
            saveInteraction.mutate(
              { interactionId: interaction?.id ?? null, input },
              {
                onSuccess: () => {
                  toast.success('Interação salva')
                  onClose()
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
        <AlertDialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle>Excluir esta interação?</AlertDialogTitle>
              <AlertDialogDescription>A conversa será apagada. O status do contato não muda. Essa ação não pode ser desfeita.</AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel>Cancelar</AlertDialogCancel>
              <AlertDialogAction variant="destructive" disabled={deleteInteraction.isPending} onClick={handleDelete}>
                Excluir interação
              </AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      </InteractionDialogContent>
    </Dialog>
  )
}
