import { useEffect, useRef, type ChangeEvent } from 'react'
import { useSearchParams } from 'react-router'
import { CloudIcon, FileUpIcon, LinkIcon, UnlinkIcon } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthorizeGoogle, useDisconnectGoogle, useGoogleDriveStatus, useRemoveGoogleClient, useSaveGoogleClient } from './queries'

export function GoogleDriveCard() {
  const { data: status, isLoading } = useGoogleDriveStatus()
  useAuthorizationResultToast()

  if (isLoading || !status) return <Skeleton className="h-20" />

  return (
    <div className="grid gap-3 rounded-xl border border-neutral-200 p-4">
      <div className="flex items-start gap-3">
        <CloudIcon className="mt-0.5 size-5 text-neutral-500" />
        <div className="min-w-0 flex-1">
          <p className="text-sm font-medium text-neutral-900">Google Drive</p>
          <p className="text-xs text-neutral-500">
            {status.connected
              ? `Conectado${status.accountEmail ? ` como ${status.accountEmail}` : ''}. Os backups vão para a pasta “Basic CRM - Backups”.`
              : status.clientConfigured
                ? 'Credencial enviada. Falta autorizar o acesso à sua conta.'
                : 'Ainda não configurado.'}
          </p>
          {status.problem && <p className="mt-1 text-xs text-amber-700">{status.problem}</p>}
        </div>
        <GoogleActions connected={status.connected} clientConfigured={status.clientConfigured} />
      </div>
      {!status.clientConfigured && <SetupSteps />}
    </div>
  )
}

function GoogleActions({ connected, clientConfigured }: { connected: boolean; clientConfigured: boolean }) {
  const authorize = useAuthorizeGoogle()
  const disconnect = useDisconnectGoogle()
  const removeClient = useRemoveGoogleClient()

  if (connected) {
    return (
      <Button
        variant="outline"
        size="sm"
        disabled={disconnect.isPending}
        onClick={() => disconnect.mutate(undefined, { onSuccess: () => toast.success('Google Drive desconectado') })}
      >
        <UnlinkIcon /> Desconectar
      </Button>
    )
  }

  if (!clientConfigured) return <ClientUploadButton />

  return (
    <div className="flex gap-2">
      <Button variant="ghost" size="sm" disabled={removeClient.isPending} onClick={() => removeClient.mutate()}>
        Trocar credencial
      </Button>
      <Button size="sm" disabled={authorize.isPending} onClick={() => authorize.mutate(undefined, { onSuccess: ({ url }) => window.location.assign(url) })}>
        <LinkIcon /> Conectar com o Google
      </Button>
    </div>
  )
}

function ClientUploadButton() {
  const input = useRef<HTMLInputElement>(null)
  const save = useSaveGoogleClient()

  async function handleFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    save.mutate(await file.text(), { onSuccess: () => toast.success('Credencial salva. Agora conecte sua conta.') })
  }

  return (
    <>
      <input ref={input} type="file" accept=".json,application/json" className="hidden" onChange={handleFile} />
      <Button variant="outline" size="sm" disabled={save.isPending} onClick={() => input.current?.click()}>
        <FileUpIcon /> Enviar credencial
      </Button>
    </>
  )
}

function SetupSteps() {
  return (
    <details className="group rounded-lg bg-neutral-50 px-4 py-3 text-sm text-neutral-700">
      <summary className="cursor-pointer text-sm font-medium text-neutral-800">Como criar a credencial no Google</summary>
      <ol className="mt-3 grid list-decimal gap-1.5 pl-5 text-[13px]">
        <li>
          Abra o{' '}
          <a href="https://console.cloud.google.com/" target="_blank" rel="noreferrer" className="underline underline-offset-2">
            Google Cloud Console
          </a>{' '}
          e crie um projeto (ex.: “Basic CRM”).
        </li>
        <li>Em “APIs e serviços”, ative a <strong>Google Drive API</strong>.</li>
        <li>
          Configure a tela de consentimento (Google Auth Platform). Se a conta for do Google Workspace, escolha o público{' '}
          <strong>Interno</strong>. Se for uma conta comum, escolha <strong>Externo</strong> e depois publique o app: em modo de teste, o Google
          derruba a autorização a cada 7 dias.
        </li>
        <li>
          Em “Clientes”, crie um cliente OAuth do tipo <strong>App para computador</strong> e baixe o arquivo JSON.
        </li>
        <li>Clique em “Enviar credencial”, escolha esse arquivo e depois clique em “Conectar com o Google”.</li>
      </ol>
      <p className="mt-3 text-xs text-neutral-500">
        O sistema só pede acesso aos arquivos que ele mesmo cria no seu Drive. A credencial e a autorização ficam só neste computador.
      </p>
    </details>
  )
}

function useAuthorizationResultToast() {
  const [params, setParams] = useSearchParams()
  const result = params.get('google')
  const message = params.get('message')

  useEffect(() => {
    if (!result) return
    if (result === 'connected') toast.success('Google Drive conectado')
    else toast.error(message || 'Não foi possível conectar ao Google Drive')
    setParams({}, { replace: true })
  }, [result, message, setParams])
}
