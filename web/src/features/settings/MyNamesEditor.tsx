import { useState, type FormEvent } from 'react'
import { XIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useMyNames, useUpdateMyNames } from './queries'

export function MyNamesEditor() {
  const { data: names = [] } = useMyNames()
  const updateNames = useUpdateMyNames()
  const [newName, setNewName] = useState('')

  function handleAdd(event: FormEvent) {
    event.preventDefault()
    if (!newName.trim()) return
    updateNames.mutate([...names, newName], { onSuccess: () => setNewName('') })
  }

  return (
    <div className="grid gap-4">
      {names.length > 0 && (
        <ul className="flex flex-wrap gap-2">
          {names.map((name) => (
            <li key={name} className="flex items-center gap-1 rounded-full bg-neutral-100 py-1 pr-1 pl-3 text-sm text-neutral-800">
              {name}
              <Button
                variant="ghost"
                size="icon-xs"
                className="rounded-full"
                aria-label={`Remover ${name}`}
                disabled={updateNames.isPending}
                onClick={() => updateNames.mutate(names.filter((other) => other !== name))}
              >
                <XIcon />
              </Button>
            </li>
          ))}
        </ul>
      )}

      <form onSubmit={handleAdd} className="flex max-w-md gap-2">
        <Input value={newName} onChange={(event) => setNewName(event.target.value)} placeholder="Ex.: Victor" aria-label="Novo nome" maxLength={160} />
        <Button type="submit" disabled={!newName.trim() || updateNames.isPending}>
          Adicionar
        </Button>
      </form>
    </div>
  )
}
