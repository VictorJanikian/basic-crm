import { Link } from 'react-router'
import { Button } from '@/components/ui/button'

export function NotFoundState() {
  return (
    <div className="flex h-full flex-col items-center justify-center gap-4 text-center">
      <p className="text-sm text-neutral-500">Projeto não encontrado.</p>
      <Button variant="outline" asChild>
        <Link to="/">Voltar ao início</Link>
      </Button>
    </div>
  )
}
