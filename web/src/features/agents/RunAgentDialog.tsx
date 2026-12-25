import { useState, type FormEvent } from 'react'
import { PlayIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import type { Agent } from './types'

type RunAgentDialogProps = {
  agent: Agent | null
  pending: boolean
  onOpenChange: (open: boolean) => void
  onRun: (inputs: Record<string, string>) => void
}

/** Pede os campos {{...}} da tarefa. Os últimos valores usados vêm preenchidos. */
export function RunAgentDialog({ agent, pending, onOpenChange, onRun }: RunAgentDialogProps) {
  return (
    <Dialog open={agent !== null} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">{agent && <RunForm agent={agent} pending={pending} onCancel={() => onOpenChange(false)} onRun={onRun} />}</DialogContent>
    </Dialog>
  )
}

function RunForm({ agent, pending, onCancel, onRun }: { agent: Agent; pending: boolean; onCancel: () => void; onRun: (inputs: Record<string, string>) => void }) {
  const [values, setValues] = useState<Record<string, string>>(() =>
    Object.fromEntries(agent.fields.map((field) => [field, agent.lastRun?.inputs[field] ?? ''])),
  )
  const complete = agent.fields.every((field) => values[field]?.trim())

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (complete) onRun(values)
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      <DialogHeader>
        <DialogTitle>{agent.name}</DialogTitle>
        <DialogDescription>Preencha os campos desta execução.</DialogDescription>
      </DialogHeader>

      {agent.fields.map((field, index) => (
        <div key={field} className="grid gap-2">
          <Label htmlFor={`field-${index}`} className="capitalize">
            {field}
          </Label>
          <Input
            id={`field-${index}`}
            autoFocus={index === 0}
            value={values[field] ?? ''}
            onChange={(event) => setValues((current) => ({ ...current, [field]: event.target.value }))}
            maxLength={500}
          />
        </div>
      ))}

      <DialogFooter>
        <Button type="button" variant="ghost" onClick={onCancel}>
          Cancelar
        </Button>
        <Button type="submit" disabled={pending || !complete}>
          <PlayIcon /> Executar
        </Button>
      </DialogFooter>
    </form>
  )
}
