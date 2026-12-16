import { useState } from 'react'
import { Navigate } from 'react-router'
import { FolderPlusIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { CreateProjectDialog } from '@/features/projects/CreateProjectDialog'
import { useProjects } from '@/features/projects/queries'

export function HomePage() {
  const { data: projects, isLoading } = useProjects()
  const [creating, setCreating] = useState(false)

  if (isLoading) return null

  const firstActive = projects?.find((project) => !project.isArchived)
  if (firstActive) return <Navigate to={`/projects/${firstActive.id}`} replace />

  return (
    <div className="flex h-full flex-col items-center justify-center gap-5 px-6 text-center">
      <div className="flex size-12 items-center justify-center rounded-2xl bg-neutral-50 text-neutral-400 ring-1 ring-neutral-100">
        <FolderPlusIcon className="size-5" />
      </div>
      <div className="grid gap-1.5">
        <h1 className="text-xl font-semibold tracking-tight">Bem-vindo ao Basic CRM</h1>
        <p className="max-w-sm text-sm text-neutral-500">
          Comece criando um projeto. Cada projeto tem seus contatos e seu próprio funil de etapas.
        </p>
      </div>
      <Button onClick={() => setCreating(true)}>Criar primeiro projeto</Button>
      <CreateProjectDialog open={creating} onOpenChange={setCreating} />
    </div>
  )
}
