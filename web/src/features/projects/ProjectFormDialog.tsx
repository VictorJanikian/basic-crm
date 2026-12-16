import { useState, type FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ColorSwatches } from '@/components/ColorPicker'
import { defaultProjectColor } from '@/lib/colors'
import type { ProjectInput } from './types'

type ProjectFormDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: string
  submitLabel: string
  initialValue?: ProjectInput
  pending: boolean
  onSubmit: (input: ProjectInput) => void
}

export function ProjectFormDialog(props: ProjectFormDialogProps) {
  return (
    <Dialog open={props.open} onOpenChange={props.onOpenChange}>
      <DialogContent className="sm:max-w-md">
        {props.open && <ProjectForm {...props} />}
      </DialogContent>
    </Dialog>
  )
}

function ProjectForm({ title, description, submitLabel, initialValue, pending, onSubmit, onOpenChange }: ProjectFormDialogProps) {
  const [name, setName] = useState(initialValue?.name ?? '')
  const [color, setColor] = useState(initialValue?.color ?? defaultProjectColor)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    onSubmit({ name: name.trim(), color })
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-6">
      <DialogHeader>
        <DialogTitle>{title}</DialogTitle>
        {description && <DialogDescription>{description}</DialogDescription>}
      </DialogHeader>

      <div className="grid gap-2">
        <Label htmlFor="project-name">Nome</Label>
        <Input
          id="project-name"
          autoFocus
          value={name}
          onChange={(event) => setName(event.target.value)}
          placeholder="Ex.: Lila, Sites para advocacia…"
          maxLength={120}
        />
      </div>

      <div className="grid gap-3">
        <Label>Cor</Label>
        <ColorSwatches value={color} onChange={setColor} />
      </div>

      <DialogFooter>
        <Button type="button" variant="ghost" onClick={() => onOpenChange(false)}>
          Cancelar
        </Button>
        <Button type="submit" disabled={pending || name.trim().length === 0}>
          {submitLabel}
        </Button>
      </DialogFooter>
    </form>
  )
}
