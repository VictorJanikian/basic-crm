import { useState, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router'
import { ArchiveIcon, ArchiveRestoreIcon, ArrowLeftIcon, Trash2Icon } from 'lucide-react'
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
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { ColorSwatches } from '@/components/ColorPicker'
import { StatusDots } from '@/components/StatusDots'
import { useDeleteProject, useProject, useSetProjectArchived, useUpdateProject } from '@/features/projects/queries'
import type { ProjectDetail } from '@/features/projects/types'
import { useProjectIdParam } from '@/features/projects/useProjectIdParam'
import { StageEditor } from '@/features/stages/StageEditor'
import { CustomFieldsEditor } from '@/features/customFields/CustomFieldsEditor'
import { NotFoundState } from './NotFoundState'

export function ProjectSettingsPage() {
  const projectId = useProjectIdParam()
  const { data: project, isLoading, isError } = useProject(projectId)

  if (isLoading) {
    return (
      <div className="mx-auto grid max-w-3xl gap-6 px-10 py-10">
        <Skeleton className="h-8 w-64" />
        <Skeleton className="h-48" />
        <Skeleton className="h-72" />
      </div>
    )
  }
  if (isError || !project) return <NotFoundState />

  const ordered = [...project.stages].sort((a, b) => a.order - b.order)
  const previewStage = ordered.filter((stage) => !stage.isExit)[Math.min(1, ordered.length - 1)]

  return (
    <div className="mx-auto max-w-3xl px-10 py-10">
      <Link
        to={`/projects/${project.id}`}
        className="inline-flex items-center gap-1.5 text-sm text-neutral-500 transition-colors hover:text-neutral-900"
      >
        <ArrowLeftIcon className="size-4" /> {project.name}
      </Link>
      <h1 className="mt-3 text-2xl font-semibold tracking-tight">Configurações do projeto</h1>

      <div className="mt-8 grid gap-6">
        <Section title="Geral">
          <GeneralForm key={`${project.name}-${project.color}`} project={project} />
        </Section>

        <Section
          title="Funil"
          aside={
            <div className="flex items-center gap-3 rounded-lg bg-neutral-50 px-3 py-2">
              <span className="text-xs text-neutral-400">Prévia</span>
              <StatusDots stages={ordered} currentStageId={previewStage?.id ?? null} />
            </div>
          }
        >
          <StageEditor projectId={project.id} stages={project.stages} />
        </Section>

        <Section
          title="Campos personalizados"
          description="Informações extras dos contatos deste projeto. Aparecem como colunas na tabela e no formulário."
        >
          <CustomFieldsEditor projectId={project.id} fields={project.customFields} />
        </Section>

        <DangerZone project={project} />
      </div>
    </div>
  )
}

type SectionProps = { title: string; description?: string; aside?: ReactNode; children: ReactNode }

function Section({ title, description, aside, children }: SectionProps) {
  return (
    <section className="rounded-2xl border border-neutral-200 p-6">
      <div className="mb-5 flex items-center justify-between gap-4">
        <div>
          <h2 className="text-base font-semibold tracking-tight">{title}</h2>
          {description && <p className="mt-0.5 text-sm text-neutral-500">{description}</p>}
        </div>
        {aside}
      </div>
      {children}
    </section>
  )
}

function GeneralForm({ project }: { project: ProjectDetail }) {
  const updateProject = useUpdateProject(project.id)
  const [name, setName] = useState(project.name)
  const [color, setColor] = useState(project.color)
  const changed = name.trim() !== project.name || color !== project.color

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    updateProject.mutate({ name: name.trim(), color }, { onSuccess: () => toast.success('Projeto atualizado') })
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      <div className="grid gap-2">
        <Label htmlFor="settings-project-name">Nome</Label>
        <Input id="settings-project-name" value={name} onChange={(event) => setName(event.target.value)} maxLength={120} />
      </div>
      <div className="grid gap-3">
        <Label>Cor</Label>
        <ColorSwatches value={color} onChange={setColor} />
      </div>
      <div className="flex justify-end">
        <Button type="submit" disabled={!changed || name.trim().length === 0 || updateProject.isPending}>
          Salvar alterações
        </Button>
      </div>
    </form>
  )
}

function DangerZone({ project }: { project: ProjectDetail }) {
  const navigate = useNavigate()
  const setArchived = useSetProjectArchived(project.id)
  const deleteProject = useDeleteProject(project.id)
  const [confirmingDelete, setConfirmingDelete] = useState(false)

  function toggleArchived() {
    const archive = !project.isArchived
    setArchived.mutate(archive, {
      onSuccess: () => toast.success(archive ? 'Projeto arquivado' : 'Projeto restaurado'),
    })
  }

  function handleDelete() {
    deleteProject.mutate(undefined, {
      onSuccess: () => {
        toast.success(`Projeto "${project.name}" excluído`)
        navigate('/', { replace: true })
      },
    })
  }

  return (
    <section className="rounded-2xl border border-neutral-200 p-6">
      <h2 className="mb-5 text-base font-semibold tracking-tight">Zona de cuidado</h2>
      <div className="grid gap-5">
        <DangerRow
          title={project.isArchived ? 'Restaurar projeto' : 'Arquivar projeto'}
          description={
            project.isArchived
              ? 'O projeto volta para a lista principal.'
              : 'Some da lista principal, mas nada é apagado. Você pode restaurar quando quiser.'
          }
        >
          <Button variant="outline" onClick={toggleArchived} disabled={setArchived.isPending}>
            {project.isArchived ? <ArchiveRestoreIcon /> : <ArchiveIcon />}
            {project.isArchived ? 'Restaurar' : 'Arquivar'}
          </Button>
        </DangerRow>
        <div className="h-px bg-neutral-100" />
        <DangerRow
          title="Excluir projeto"
          description="Apaga definitivamente o projeto, seus contatos, interações e histórico."
        >
          <Button variant="destructive" onClick={() => setConfirmingDelete(true)}>
            <Trash2Icon /> Excluir
          </Button>
        </DangerRow>
      </div>

      <AlertDialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Excluir “{project.name}”?</AlertDialogTitle>
            <AlertDialogDescription>
              {project.contactCount > 0
                ? `Os ${project.contactCount} contato(s), interações e todo o histórico deste projeto serão apagados. `
                : ''}
              Essa ação não pode ser desfeita.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancelar</AlertDialogCancel>
            <AlertDialogAction variant="destructive" onClick={handleDelete} disabled={deleteProject.isPending}>
              Excluir projeto
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}

function DangerRow({ title, description, children }: { title: string; description: string; children: ReactNode }) {
  return (
    <div className="flex items-center justify-between gap-6">
      <div>
        <p className="text-sm font-medium text-neutral-900">{title}</p>
        <p className="text-sm text-neutral-500">{description}</p>
      </div>
      {children}
    </div>
  )
}
