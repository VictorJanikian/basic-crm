import { useState } from 'react'
import { CheckIcon, CopyIcon, KeyRoundIcon, RefreshCwIcon } from 'lucide-react'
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
import { Skeleton } from '@/components/ui/skeleton'
import { formatInstant } from '@/lib/format'
import { useApiKeyStatus, useGenerateApiKey, useRevokeApiKey } from './queries'

const mcpUrl = `${window.location.origin}/mcp`

type Confirmation = 'regenerate' | 'revoke' | null

export function AgentAccessSection() {
  const { data: status, isLoading } = useApiKeyStatus()
  const generate = useGenerateApiKey()
  const [newKey, setNewKey] = useState<string | null>(null)
  const [confirmation, setConfirmation] = useState<Confirmation>(null)

  if (isLoading || !status) return <Skeleton className="h-20" />

  function generateKey() {
    generate.mutate(undefined, {
      onSuccess: ({ key }) => {
        setNewKey(key)
        setConfirmation(null)
      },
    })
  }

  return (
    <div className="grid min-w-0 gap-4">
      <div className="flex items-start gap-3 rounded-xl border border-neutral-200 p-4">
        <KeyRoundIcon className="mt-0.5 size-5 text-neutral-500" />
        <div className="min-w-0 flex-1">
          <p className="text-sm font-medium text-neutral-900">Chave de API</p>
          <p className="text-xs text-neutral-500">
            {status.configured
              ? `Ativa, terminada em …${status.hint}, criada em ${formatInstant(status.createdAt!)}.`
              : 'Nenhuma chave gerada. Agentes e scripts não conseguem acessar o CRM.'}
          </p>
        </div>
        {status.configured ? (
          <div className="flex gap-2">
            <Button variant="ghost" size="sm" onClick={() => setConfirmation('revoke')}>
              Revogar
            </Button>
            <Button variant="outline" size="sm" onClick={() => setConfirmation('regenerate')}>
              <RefreshCwIcon /> Gerar nova chave
            </Button>
          </div>
        ) : (
          <Button size="sm" disabled={generate.isPending} onClick={generateKey}>
            <KeyRoundIcon /> Gerar chave
          </Button>
        )}
      </div>

      {newKey && <NewKeyPanel apiKey={newKey} onDone={() => setNewKey(null)} />}

      <div className="flex min-w-0 items-center gap-3 text-sm">
        <span className="shrink-0 text-neutral-500">Endereço do servidor MCP</span>
        <code className="min-w-0 truncate rounded-md bg-neutral-100 px-2 py-1 text-[13px] text-neutral-800">{mcpUrl}</code>
        <CopyButton text={mcpUrl} label="Copiar endereço" />
      </div>

      <ConfirmationDialog
        confirmation={confirmation}
        pending={generate.isPending}
        onRegenerate={generateKey}
        onClose={() => setConfirmation(null)}
      />
    </div>
  )
}

function NewKeyPanel({ apiKey, onDone }: { apiKey: string; onDone: () => void }) {
  const claudeCodeCommand = `claude mcp add --transport http basic-crm ${mcpUrl} --header "Authorization: Bearer ${apiKey}"`
  const jsonConfig = JSON.stringify(
    { mcpServers: { 'basic-crm': { type: 'http', url: mcpUrl, headers: { Authorization: `Bearer ${apiKey}` } } } },
    null,
    2,
  )

  return (
    <div className="grid min-w-0 gap-4 rounded-xl border border-emerald-200 bg-emerald-50/50 p-4">
      <div>
        <p className="text-sm font-medium text-neutral-900">Sua nova chave</p>
        <p className="text-xs text-neutral-600">
          Copie agora: por segurança, ela não aparece de novo. Se perder, é só gerar outra.
        </p>
      </div>

      <Snippet text={apiKey} label="Copiar chave" />

      <div className="grid min-w-0 gap-1.5">
        <p className="text-xs font-medium text-neutral-700">No Claude Code, rode no terminal:</p>
        <Snippet text={claudeCodeCommand} label="Copiar comando" />
      </div>

      <div className="grid min-w-0 gap-1.5">
        <p className="text-xs font-medium text-neutral-700">Em outros clientes MCP, use esta configuração:</p>
        <Snippet text={jsonConfig} label="Copiar configuração" multiline />
      </div>

      <div className="flex justify-end">
        <Button size="sm" variant="outline" onClick={onDone}>
          Pronto, já copiei
        </Button>
      </div>
    </div>
  )
}

function Snippet({ text, label, multiline = false }: { text: string; label: string; multiline?: boolean }) {
  return (
    <div className="flex min-w-0 items-start gap-2 rounded-lg border border-neutral-200 bg-white p-2 pl-3">
      <pre
        className={`min-w-0 flex-1 py-1 font-mono text-[12.5px] text-neutral-800 ${multiline ? 'whitespace-pre' : 'whitespace-pre-wrap [overflow-wrap:anywhere]'} overflow-x-auto`}
      >
        {text}
      </pre>
      <CopyButton text={text} label={label} />
    </div>
  )
}

function CopyButton({ text, label }: { text: string; label: string }) {
  const [copied, setCopied] = useState(false)

  async function copy() {
    await navigator.clipboard.writeText(text)
    setCopied(true)
    toast.success('Copiado')
    setTimeout(() => setCopied(false), 1500)
  }

  return (
    <Button variant="ghost" size="icon-sm" aria-label={label} title={label} onClick={copy} className="shrink-0">
      {copied ? <CheckIcon className="text-emerald-600" /> : <CopyIcon />}
    </Button>
  )
}

function ConfirmationDialog({
  confirmation,
  pending,
  onRegenerate,
  onClose,
}: {
  confirmation: Confirmation
  pending: boolean
  onRegenerate: () => void
  onClose: () => void
}) {
  const revoke = useRevokeApiKey()
  const busy = pending || revoke.isPending

  return (
    <AlertDialog open={confirmation !== null} onOpenChange={(open) => !open && !busy && onClose()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{confirmation === 'revoke' ? 'Revogar a chave de API?' : 'Gerar uma nova chave?'}</AlertDialogTitle>
          <AlertDialogDescription>
            {confirmation === 'revoke'
              ? 'Os agentes configurados com a chave atual perdem o acesso ao CRM na hora. Você pode gerar outra quando quiser.'
              : 'A chave atual para de funcionar na hora. Os agentes que a usam precisam ser configurados de novo com a nova.'}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={busy}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant={confirmation === 'revoke' ? 'destructive' : 'default'}
            disabled={busy}
            onClick={(event) => {
              event.preventDefault()
              if (confirmation === 'regenerate') {
                onRegenerate()
                return
              }
              revoke.mutate(undefined, {
                onSuccess: () => {
                  toast.success('Chave revogada')
                  onClose()
                },
              })
            }}
          >
            {confirmation === 'revoke' ? 'Revogar' : 'Gerar nova chave'}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
