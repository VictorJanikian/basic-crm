import type { ReactNode } from 'react'
import { DialogContent } from '@/components/ui/dialog'

/** Com algo preenchido, Esc e clique fora não fecham: perder a marcação dos balões custaria caro. */
export function InteractionDialogContent({ dirty, children }: { dirty: boolean; children: ReactNode }) {
  const keepOpenWhenDirty = (event: Event) => {
    if (dirty) event.preventDefault()
  }

  return (
    <DialogContent
      className="flex max-h-[90svh] flex-col sm:max-w-2xl"
      aria-describedby={undefined}
      onEscapeKeyDown={keepOpenWhenDirty}
      onInteractOutside={keepOpenWhenDirty}
    >
      {children}
    </DialogContent>
  )
}
