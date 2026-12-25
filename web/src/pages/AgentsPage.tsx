import { useState } from 'react'
import { BotIcon, MoreHorizontalIcon, PencilIcon, PlayIcon, PlusIcon, Trash2Icon } from 'lucide-react'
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
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'
import { Skeleton } from '@/components/ui/skeleton'
import { AgentFormDialog } from '@/features/agents/AgentFormDialog'
import { AgentRunDialog } from '@/features/agents/AgentRunDialog'
import { leadResearchExample, type AgentTemplate } from '@/features/agents/examples'
import { useAgentRuns, useAgents, useDeleteAgent, useStartAgentRun } from '@/features/agents/queries'
import { RunAgentDialog } from '@/features/agents/RunAgentDialog'
import { RunStatusBadge } from '@/features/agents/RunStatusBadge'
import type { Agent } from '@/features/agents/types'
import { formatInstant } from '@/lib/format'

type FormState = { agent?: Agent; template?: AgentTemplate } | null

export function AgentsPage() {
  const { data: agents, isLoading } = useAgents()
  const { data: runs } = useAgentRuns()
  const startRun = useStartAgentRun()
  const deleteAgent = useDeleteAgent()
  const [form, setForm] = useState<FormState>(null)
  const [askingInputs, setAskingInputs] = useState<Agent | null>(null)
  const [deleting, setDeleting] = useState<Agent | null>(null)
  const [openRunId, setOpenRunId] = useState<number | null>(null)

  function run(agent: Agent, inputs: Record<string, string> = {}) {
    startRun.mutate(
      { agentId: agent.id, inputs },
      {
        onSuccess: (view) => {
          setAskingInputs(null)
          setOpenRunId(view.run.id)
        },
      },
    )
  }

  return (
    <div className="mx-auto max-w-4xl px-10 py-10">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Agentes</h1>
          <p className="mt-1 text-sm text-neutral-500">
            Tarefas salvas que o Claude executa sozinho: pesquisar leads, completar cadastros, revisar o funil.
          </p>
        </div>
        <Button onClick={() => setForm({})}>
          <PlusIcon /> Novo agente
        </Button>
      </div>

      <div className="mt-8 grid gap-3">
        {isLoading && (
          <>
            <Skeleton className="h-20" />
            <Skeleton className="h-20" />
          </>
        )}

        {agents?.length === 0 && (
          <div className="rounded-xl border border-dashed border-neutral-200 px-6 py-10 text-center">
            <BotIcon className="mx-auto size-6 text-neutral-300" />
            <p className="mt-3 text-sm text-neutral-600">Nenhum agente ainda.</p>
            <p className="mt-1 text-sm text-neutral-400">Comece por um exemplo ou peça ao Assistente para criar um.</p>
            <Button variant="outline" size="sm" className="mt-4" onClick={() => setForm({ template: leadResearchExample })}>
              Usar o exemplo "Pesquisar leads"
            </Button>
          </div>
        )}

        {agents?.map((agent) => (
          <div key={agent.id} className="flex items-center gap-4 rounded-xl border border-neutral-100 px-5 py-4">
            <div className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-neutral-100 text-neutral-500">
              <BotIcon className="size-4" />
            </div>
            <div className="min-w-0 flex-1">
              <div className="flex items-center gap-2">
                <span className="truncate text-sm font-medium text-neutral-900">{agent.name}</span>
                {agent.projectName && <span className="shrink-0 rounded-full bg-neutral-100 px-2 py-0.5 text-xs text-neutral-500">{agent.projectName}</span>}
              </div>
              {agent.description && <p className="mt-0.5 truncate text-sm text-neutral-500">{agent.description}</p>}
              {agent.lastRun && (
                <button
                  onClick={() => setOpenRunId(agent.lastRun!.id)}
                  className="mt-1.5 flex items-center gap-2 text-xs text-neutral-400 hover:text-neutral-600"
                >
                  <RunStatusBadge status={agent.lastRun.status} />
                  Última execução {formatInstant(agent.lastRun.startedAt)}
                </button>
              )}
            </div>
            <Button
              size="sm"
              disabled={startRun.isPending}
              onClick={() => (agent.fields.length > 0 ? setAskingInputs(agent) : run(agent))}
            >
              <PlayIcon /> Executar
            </Button>
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button variant="ghost" size="icon-sm" aria-label={`Mais opções de ${agent.name}`}>
                  <MoreHorizontalIcon />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end">
                <DropdownMenuItem onSelect={() => setForm({ agent })}>
                  <PencilIcon /> Editar
                </DropdownMenuItem>
                <DropdownMenuItem variant="destructive" onSelect={() => setDeleting(agent)}>
                  <Trash2Icon /> Excluir
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </div>
        ))}
      </div>

      {runs && runs.length > 0 && (
        <section className="mt-12">
          <h2 className="text-sm font-medium text-neutral-900">Execuções recentes</h2>
          <ul className="mt-3 divide-y divide-neutral-100 rounded-xl border border-neutral-100">
            {runs.map((run) => (
              <li key={run.id}>
                <button onClick={() => setOpenRunId(run.id)} className="flex w-full items-center gap-3 px-5 py-3 text-left hover:bg-neutral-50">
                  <RunStatusBadge status={run.status} />
                  <span className="truncate text-sm text-neutral-800">{run.agentName}</span>
                  <span className="truncate text-xs text-neutral-400">{Object.values(run.inputs).join(' · ')}</span>
                  <span className="ml-auto shrink-0 text-xs text-neutral-400">{formatInstant(run.startedAt)}</span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}

      <AgentFormDialog open={form !== null} onOpenChange={(open) => !open && setForm(null)} agent={form?.agent} template={form?.template} />
      <RunAgentDialog
        agent={askingInputs}
        pending={startRun.isPending}
        onOpenChange={(open) => !open && setAskingInputs(null)}
        onRun={(inputs) => askingInputs && run(askingInputs, inputs)}
      />
      <AgentRunDialog runId={openRunId} onOpenChange={(open) => !open && setOpenRunId(null)} />

      <AlertDialog open={deleting !== null} onOpenChange={(open) => !open && setDeleting(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Excluir "{deleting?.name}"?</AlertDialogTitle>
            <AlertDialogDescription>O histórico de execuções dele também é apagado. Os contatos que ele cadastrou continuam no CRM.</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancelar</AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              onClick={() =>
                deleting &&
                deleteAgent.mutate(deleting.id, {
                  onSuccess: () => toast.success('Agente excluído'),
                })
              }
            >
              Excluir
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
