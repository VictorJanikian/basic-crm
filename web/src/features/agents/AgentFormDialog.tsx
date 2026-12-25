import { useState, type FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Textarea } from '@/components/ui/textarea'
import { useProjects } from '@/features/projects/queries'
import { useSaveAgent } from './queries'
import type { AgentTemplate } from './examples'
import type { Agent } from './types'

const noProject = 'none'

type AgentFormDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  agent?: Agent
  template?: AgentTemplate
}

export function AgentFormDialog(props: AgentFormDialogProps) {
  return (
    <Dialog open={props.open} onOpenChange={props.onOpenChange}>
      <DialogContent className="sm:max-w-2xl">{props.open && <AgentForm {...props} />}</DialogContent>
    </Dialog>
  )
}

function AgentForm({ agent, template, onOpenChange }: AgentFormDialogProps) {
  const { data: projects } = useProjects()
  const save = useSaveAgent(agent?.id)
  const [name, setName] = useState(agent?.name ?? template?.name ?? '')
  const [description, setDescription] = useState(agent?.description ?? template?.description ?? '')
  const [prompt, setPrompt] = useState(agent?.prompt ?? template?.prompt ?? '')
  const [projectId, setProjectId] = useState<string>(agent?.projectId ? String(agent.projectId) : noProject)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate(
      {
        name: name.trim(),
        description: description.trim() || null,
        prompt: prompt.trim(),
        projectId: projectId === noProject ? null : Number(projectId),
      },
      { onSuccess: () => onOpenChange(false) },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      <DialogHeader>
        <DialogTitle>{agent ? 'Editar agente' : 'Novo agente'}</DialogTitle>
        <DialogDescription>
          Uma tarefa salva que roda sozinha quando você clica em Executar. Escreva {'{{campo}}'} para o que muda a cada vez,
          como {'{{cidade}}'}: o valor é pedido na hora de rodar.
        </DialogDescription>
      </DialogHeader>

      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-2">
          <Label htmlFor="agent-name">Nome</Label>
          <Input id="agent-name" autoFocus value={name} onChange={(event) => setName(event.target.value)} maxLength={100} placeholder="Ex.: Pesquisar leads" />
        </div>
        <div className="grid gap-2">
          <Label>Projeto</Label>
          <Select value={projectId} onValueChange={setProjectId}>
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={noProject}>Nenhum em especial</SelectItem>
              {projects
                ?.filter((project) => !project.isArchived)
                .map((project) => (
                  <SelectItem key={project.id} value={String(project.id)}>
                    {project.name}
                  </SelectItem>
                ))}
            </SelectContent>
          </Select>
        </div>
      </div>

      <div className="grid gap-2">
        <Label htmlFor="agent-description">Descrição</Label>
        <Input
          id="agent-description"
          value={description}
          onChange={(event) => setDescription(event.target.value)}
          maxLength={300}
          placeholder="Uma frase sobre o que ele faz (opcional)"
        />
      </div>

      <div className="grid gap-2">
        <Label htmlFor="agent-prompt">Tarefa</Label>
        <Textarea
          id="agent-prompt"
          value={prompt}
          onChange={(event) => setPrompt(event.target.value)}
          className="max-h-80 min-h-40 font-mono text-xs leading-relaxed"
          placeholder="Descreva a tarefa como faria para uma pessoa que vai executá-la sozinha."
        />
      </div>

      <DialogFooter>
        <Button type="button" variant="ghost" onClick={() => onOpenChange(false)}>
          Cancelar
        </Button>
        <Button type="submit" disabled={save.isPending || !name.trim() || !prompt.trim()}>
          {agent ? 'Salvar' : 'Criar agente'}
        </Button>
      </DialogFooter>
    </form>
  )
}
