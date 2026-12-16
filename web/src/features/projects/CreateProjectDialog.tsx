import { useNavigate } from 'react-router'
import { toast } from 'sonner'
import { ProjectFormDialog } from './ProjectFormDialog'
import { useCreateProject } from './queries'

type CreateProjectDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
}

export function CreateProjectDialog({ open, onOpenChange }: CreateProjectDialogProps) {
  const navigate = useNavigate()
  const createProject = useCreateProject()

  return (
    <ProjectFormDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Novo projeto"
      description="Cada projeto tem seu próprio funil de etapas, que você pode ajustar depois."
      submitLabel="Criar projeto"
      pending={createProject.isPending}
      onSubmit={(input) =>
        createProject.mutate(input, {
          onSuccess: (project) => {
            onOpenChange(false)
            toast.success(`Projeto "${project.name}" criado`)
            navigate(`/projects/${project.id}`)
          },
        })
      }
    />
  )
}
