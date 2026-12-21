import { useState } from 'react'
import { ArrowDownIcon, ArrowUpIcon, FlaskConicalIcon, MoreHorizontalIcon, PencilIcon, PlusIcon, RotateCcwIcon, Trash2Icon } from 'lucide-react'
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
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Skeleton } from '@/components/ui/skeleton'
import { Switch } from '@/components/ui/switch'
import { Textarea } from '@/components/ui/textarea'
import { usePreviewConversation } from '@/features/interactions/queries'
import { ParsedMessagesPreview } from './ParsedMessagesPreview'
import { ParserProfileDialog } from './ParserProfileDialog'
import {
  useDeleteParserProfile,
  useParserProfiles,
  useReorderParserProfiles,
  useRestoreParserProfile,
  useSaveParserProfile,
} from './queries'
import { formatLabels, type ParserProfile } from './types'

type DialogState = { open: false } | { open: true; profile: ParserProfile | null }

export function ParserProfilesSection() {
  const { data: profiles, isLoading } = useParserProfiles()
  const reorder = useReorderParserProfiles()
  const [dialog, setDialog] = useState<DialogState>({ open: false })
  const [deleting, setDeleting] = useState<ParserProfile | null>(null)

  if (isLoading || !profiles) {
    return (
      <div className="grid gap-2">
        <Skeleton className="h-12" />
        <Skeleton className="h-12" />
      </div>
    )
  }

  function move(index: number, offset: -1 | 1) {
    const ids = profiles!.map((profile) => profile.id)
    ;[ids[index], ids[index + offset]] = [ids[index + offset], ids[index]]
    reorder.mutate(ids)
  }

  return (
    <div className="grid min-w-0 gap-6">
      <div className="grid min-w-0 gap-2">
        <ul className="min-w-0 divide-y divide-neutral-100 rounded-xl border border-neutral-200">
          {profiles.map((profile, index) => (
            <ProfileRow
              key={profile.id}
              profile={profile}
              canMoveUp={index > 0}
              canMoveDown={index < profiles.length - 1}
              onMove={(offset) => move(index, offset)}
              onEdit={() => setDialog({ open: true, profile })}
              onDelete={() => setDeleting(profile)}
              reordering={reorder.isPending}
            />
          ))}
        </ul>
        <div className="flex items-center justify-between gap-4">
          <p className="text-xs text-neutral-500">
            Ao colar uma conversa, vence o formato que reconhecer mais linhas. Em caso de empate, vale o que estiver mais acima.
          </p>
          <Button variant="outline" size="sm" onClick={() => setDialog({ open: true, profile: null })}>
            <PlusIcon /> Novo formato
          </Button>
        </div>
      </div>

      <RecognitionTester />

      <ParserProfileDialog
        profile={dialog.open ? dialog.profile : null}
        open={dialog.open}
        onOpenChange={(open) => !open && setDialog({ open: false })}
      />
      <DeleteProfileDialog profile={deleting} onClose={() => setDeleting(null)} />
    </div>
  )
}

type ProfileRowProps = {
  profile: ParserProfile
  canMoveUp: boolean
  canMoveDown: boolean
  reordering: boolean
  onMove: (offset: -1 | 1) => void
  onEdit: () => void
  onDelete: () => void
}

function ProfileRow({ profile, canMoveUp, canMoveDown, reordering, onMove, onEdit, onDelete }: ProfileRowProps) {
  const save = useSaveParserProfile()
  const restore = useRestoreParserProfile()

  function toggleEnabled(enabled: boolean) {
    const { name, format, pattern, dateFormat } = profile
    save.mutate({ id: profile.id, input: { name, format, pattern, dateFormat, enabled } })
  }

  function handleRestore() {
    restore.mutate(profile.id, { onSuccess: () => toast.success(`“${profile.name}” voltou ao padrão`) })
  }

  return (
    <li className="flex items-center gap-3 px-4 py-3">
      <Switch checked={profile.enabled} onCheckedChange={toggleEnabled} disabled={save.isPending} aria-label={`Usar ${profile.name}`} />
      <div className="min-w-0 flex-1">
        <p className={profile.enabled ? 'truncate text-sm font-medium text-neutral-900' : 'truncate text-sm font-medium text-neutral-400'}>
          {profile.name}
        </p>
        <p className="truncate font-mono text-[11px] text-neutral-400">{profile.pattern}</p>
      </div>
      {profile.differsFromDefault && <Badge variant="secondary">Alterado</Badge>}
      {!profile.isDefault && <Badge variant="outline">Criado por você</Badge>}
      <Badge variant="outline">{formatLabels[profile.format]}</Badge>
      <div className="flex">
        <Button variant="ghost" size="icon-sm" aria-label="Subir" disabled={!canMoveUp || reordering} onClick={() => onMove(-1)}>
          <ArrowUpIcon />
        </Button>
        <Button variant="ghost" size="icon-sm" aria-label="Descer" disabled={!canMoveDown || reordering} onClick={() => onMove(1)}>
          <ArrowDownIcon />
        </Button>
      </div>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant="ghost" size="icon-sm" aria-label={`Ações de ${profile.name}`}>
            <MoreHorizontalIcon />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-48">
          <DropdownMenuItem onSelect={onEdit}>
            <PencilIcon /> Editar e testar
          </DropdownMenuItem>
          {profile.isDefault ? (
            <DropdownMenuItem onSelect={handleRestore} disabled={!profile.differsFromDefault}>
              <RotateCcwIcon /> Restaurar padrão
            </DropdownMenuItem>
          ) : (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuItem variant="destructive" onSelect={onDelete}>
                <Trash2Icon /> Excluir
              </DropdownMenuItem>
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>
    </li>
  )
}

function DeleteProfileDialog({ profile, onClose }: { profile: ParserProfile | null; onClose: () => void }) {
  const deleteProfile = useDeleteParserProfile()

  function handleDelete() {
    if (!profile) return
    deleteProfile.mutate(profile.id, {
      onSuccess: () => {
        toast.success(`Formato “${profile.name}” excluído`)
        onClose()
      },
    })
  }

  return (
    <AlertDialog open={profile !== null} onOpenChange={(open) => !open && onClose()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Excluir “{profile?.name}”?</AlertDialogTitle>
          <AlertDialogDescription>
            As conversas já registradas não mudam. Só as próximas deixam de ser lidas com este formato.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Cancelar</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={handleDelete} disabled={deleteProfile.isPending}>
            Excluir formato
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}

function RecognitionTester() {
  const preview = usePreviewConversation()
  const [text, setText] = useState('')

  return (
    <div className="grid gap-3 rounded-xl bg-neutral-50 p-4">
      <div className="flex items-center justify-between gap-3">
        <div>
          <p className="text-sm font-medium text-neutral-900">Testar o reconhecimento</p>
          <p className="text-xs text-neutral-500">Cole uma conversa e veja qual formato a lê e como ela fica, sem salvar nada.</p>
        </div>
        <Button variant="outline" size="sm" className="bg-white" disabled={!text.trim() || preview.isPending} onClick={() => preview.mutate(text)}>
          <FlaskConicalIcon /> Testar
        </Button>
      </div>
      <Textarea value={text} onChange={(event) => setText(event.target.value)} placeholder="Cole aqui uma conversa" className="min-h-24 bg-white text-sm" aria-label="Conversa para testar" />
      {preview.data && (
        <div className="grid gap-2">
          <p className="text-sm text-neutral-700">
            {preview.data.profileName ? (
              <>
                Lido como <span className="font-medium">{preview.data.profileName}</span>
              </>
            ) : (
              'Nenhum formato reconheceu o texto: cada linha vira um balão.'
            )}
            {' · '}
            {preview.data.messages.length} mensagem(ns)
          </p>
          {preview.data.warnings.map((warning) => (
            <p key={warning} className="text-xs text-amber-700">
              {warning}
            </p>
          ))}
          <ParsedMessagesPreview messages={preview.data.messages} />
        </div>
      )}
    </div>
  )
}
