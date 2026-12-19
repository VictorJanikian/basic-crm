import { useState } from 'react'
import { ArrowRightIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { useMoveContactStage } from '@/features/contacts/queries'
import type { Contact } from '@/features/contacts/types'
import type { Stage } from '@/features/stages/types'
import { InteractionDialogContent } from './InteractionDialogContent'
import { InteractionForm } from './InteractionForm'

export type StageMove = { contact: Contact; from: Stage | undefined; to: Stage }

type MoveStageDialogProps = { projectId: number; move: StageMove | null; onClose: () => void }

export function MoveStageDialog({ projectId, move, onClose }: MoveStageDialogProps) {
  const [dirty, setDirty] = useState(false)
  const moveContact = useMoveContactStage(projectId)

  return (
    <Dialog open={move !== null} onOpenChange={(open) => !open && onClose()}>
      <InteractionDialogContent dirty={dirty}>
        {move && (
          <>
            <DialogHeader>
              <DialogTitle>{move.contact.name}</DialogTitle>
              <div className="flex items-center gap-2 text-sm text-neutral-600">
                {move.from && <StageName stage={move.from} />}
                <ArrowRightIcon className="size-4 text-neutral-400" />
                <StageName stage={move.to} />
              </div>
            </DialogHeader>
            <InteractionForm
              contactName={move.contact.name}
              interaction={null}
              submitLabel="Salvar e mudar status"
              pending={moveContact.isPending}
              onDirtyChange={setDirty}
              onSubmit={(interaction) =>
                moveContact.mutate({ contactId: move.contact.id, stageId: move.to.id, interaction }, { onSuccess: onClose })
              }
              secondaryActions={
                <Button
                  type="button"
                  variant="outline"
                  disabled={moveContact.isPending}
                  onClick={() => {
                    moveContact.mutate({ contactId: move.contact.id, stageId: move.to.id })
                    onClose()
                  }}
                >
                  Só mudar o status
                </Button>
              }
            />
          </>
        )}
      </InteractionDialogContent>
    </Dialog>
  )
}

function StageName({ stage }: { stage: Stage }) {
  return (
    <span className="flex items-center gap-1.5">
      <span className="size-2 rounded-full" style={{ backgroundColor: stage.color }} />
      {stage.name}
    </span>
  )
}
