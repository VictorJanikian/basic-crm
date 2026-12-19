import { useState } from 'react'
import { useMoveContactStage } from '@/features/contacts/queries'
import type { Contact } from '@/features/contacts/types'
import type { Stage } from '@/features/stages/types'
import type { StageMove } from './MoveStageDialog'

/** Etapas configuradas para pedir interação abrem o modal; as demais mudam direto. */
export function useStageMove(projectId: number, stages: Stage[]) {
  const [stageMove, setStageMove] = useState<StageMove | null>(null)
  const moveContact = useMoveContactStage(projectId)

  function requestMove(contact: Contact, to: Stage) {
    if (contact.stageId === to.id) return
    if (to.promptInteraction) setStageMove({ contact, from: stages.find((stage) => stage.id === contact.stageId), to })
    else moveContact.mutate({ contactId: contact.id, stageId: to.id })
  }

  return { stageMove, requestMove, closeMove: () => setStageMove(null) }
}
