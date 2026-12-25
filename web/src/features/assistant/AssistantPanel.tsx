import { useEffect, useRef, useState } from 'react'
import { useMatch } from 'react-router'
import { ArrowUpIcon, CheckIcon, LoaderCircleIcon, RotateCcwIcon, SparklesIcon, SquareIcon, XIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { cn } from '@/lib/utils'
import { AssistantMarkdown } from './AssistantMarkdown'
import { toolLabel } from './toolLabels'
import type { AssistantEntry } from './types'
import { useAssistant } from './useAssistant'

const suggestions = [
  'Quais contatos deste projeto estão parados há mais tempo?',
  'Resuma como está o funil deste projeto.',
  'Cadastre um contato a partir do texto que vou colar.',
]

export function AssistantPanel({ onClose }: { onClose: () => void }) {
  const { state, isLoading, entries, busy, streaming, send, stop, reset } = useAssistant()
  const [draft, setDraft] = useState('')
  const scrollRef = useRef<HTMLDivElement>(null)
  const projectMatch = useMatch('/projects/:projectId/*')
  const contactMatch = useMatch('/projects/:projectId/contacts/:contactId')

  const lastEntry = entries.at(-1)
  useEffect(() => {
    scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight })
  }, [entries.length, lastEntry])

  function submit(text: string) {
    if (!text.trim() || busy) return
    setDraft('')
    void send({
      text,
      projectId: projectMatch ? Number(projectMatch.params.projectId) : undefined,
      contactId: contactMatch ? Number(contactMatch.params.contactId) : undefined,
    })
  }

  const thinking = streaming && lastEntry?.kind === 'user'

  return (
    <aside className="flex h-svh w-[400px] shrink-0 flex-col border-l border-neutral-100 bg-white">
      <header className="flex h-16 items-center gap-2 border-b border-neutral-100 px-4">
        <SparklesIcon className="size-4 text-neutral-500" />
        <span className="flex-1 text-sm font-semibold text-neutral-900">Assistente</span>
        <Tooltip>
          <TooltipTrigger asChild>
            <Button variant="ghost" size="icon-sm" aria-label="Nova conversa" disabled={entries.length === 0 || busy} onClick={() => void reset()}>
              <RotateCcwIcon />
            </Button>
          </TooltipTrigger>
          <TooltipContent>Nova conversa</TooltipContent>
        </Tooltip>
        <Button variant="ghost" size="icon-sm" aria-label="Fechar assistente" onClick={onClose}>
          <XIcon />
        </Button>
      </header>

      <div ref={scrollRef} className="flex-1 overflow-y-auto px-4 py-5">
        {isLoading && (
          <div className="grid gap-3">
            <Skeleton className="h-10" />
            <Skeleton className="h-16" />
          </div>
        )}

        {state && !state.available && (
          <p className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2.5 text-sm text-amber-900">{state.unavailableReason}</p>
        )}

        {state?.available && entries.length === 0 && (
          <div className="grid gap-2 pt-2">
            <p className="mb-2 text-sm text-neutral-500">
              Pergunte sobre seus contatos, peça para cadastrar ou atualizar, ou para pesquisar algo na web.
            </p>
            {suggestions.map((suggestion) => (
              <button
                key={suggestion}
                onClick={() => setDraft(suggestion)}
                className="rounded-lg border border-neutral-200 px-3 py-2 text-left text-sm text-neutral-600 transition-colors hover:border-neutral-300 hover:text-neutral-900"
              >
                {suggestion}
              </button>
            ))}
          </div>
        )}

        <div className="grid gap-3">
          {entries.map((entry, index) => (
            <Entry key={index} entry={entry} />
          ))}
          {(thinking || (busy && !streaming)) && (
            <div className="flex items-center gap-2 text-sm text-neutral-400">
              <LoaderCircleIcon className="size-3.5 animate-spin" /> Pensando…
            </div>
          )}
        </div>
      </div>

      <form
        className="border-t border-neutral-100 p-3"
        onSubmit={(event) => {
          event.preventDefault()
          submit(draft)
        }}
      >
        <div className="flex items-end gap-2 rounded-xl border border-neutral-200 px-3 py-2 focus-within:border-neutral-400">
          <textarea
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === 'Enter' && !event.shiftKey) {
                event.preventDefault()
                submit(draft)
              }
            }}
            disabled={!state?.available}
            rows={1}
            placeholder="Escreva uma mensagem…"
            className="field-sizing-content max-h-40 min-h-6 flex-1 resize-none bg-transparent text-sm outline-none placeholder:text-neutral-400"
          />
          {busy ? (
            <Button type="button" size="icon-sm" variant="secondary" aria-label="Parar" onClick={() => void stop()}>
              <SquareIcon className="fill-current" />
            </Button>
          ) : (
            <Button type="submit" size="icon-sm" aria-label="Enviar" disabled={!draft.trim() || !state?.available}>
              <ArrowUpIcon />
            </Button>
          )}
        </div>
        <p className="mt-1.5 px-1 text-[11px] text-neutral-400">Enter envia, Shift+Enter quebra a linha.</p>
      </form>
    </aside>
  )
}

function Entry({ entry }: { entry: AssistantEntry }) {
  switch (entry.kind) {
    case 'user':
      return (
        <div className="ml-10 justify-self-end rounded-2xl rounded-br-md bg-neutral-900 px-3.5 py-2 text-sm whitespace-pre-wrap text-white">
          {entry.text}
        </div>
      )
    case 'assistant':
      return (
        <div className="text-sm leading-relaxed text-neutral-700">
          <AssistantMarkdown text={entry.text} />
        </div>
      )
    case 'tool':
      return (
        <div className="flex items-center gap-1.5 text-xs text-neutral-400">
          {entry.status === 'running' && <LoaderCircleIcon className="size-3 shrink-0 animate-spin" />}
          {entry.status === 'ok' && <CheckIcon className="size-3 shrink-0 text-emerald-500" />}
          {entry.status === 'error' && <XIcon className="size-3 shrink-0 text-red-500" />}
          <span className={cn('truncate', entry.status === 'error' && 'text-red-500')}>{toolLabel(entry.toolName, entry.toolInput)}</span>
        </div>
      )
    case 'error':
      return <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{entry.text}</p>
  }
}
