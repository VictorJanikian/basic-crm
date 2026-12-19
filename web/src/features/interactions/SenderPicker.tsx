import { cn } from '@/lib/utils'

type SenderPickerProps = {
  names: string[]
  myName: string | null
  assigned: boolean
  onPick: (myName: string | null) => void
}

export function SenderPicker({ names, myName, assigned, onPick }: SenderPickerProps) {
  return (
    <div className={cn('flex flex-wrap items-center gap-2 rounded-xl px-3 py-2 text-sm', assigned ? 'bg-neutral-50' : 'bg-amber-50')}>
      <span className="text-neutral-600">{assigned ? 'Você é' : 'Qual destes é você?'}</span>
      {names.map((name) => (
        <Choice key={name} selected={assigned && name === myName} onClick={() => onPick(name)}>
          {name}
        </Choice>
      ))}
      {names.length === 1 && (
        <Choice selected={assigned && myName === null} onClick={() => onPick(null)}>
          Não apareço aqui
        </Choice>
      )}
      {names.length > 2 && <span className="w-full text-xs text-neutral-500">Há mais de duas pessoas: todas as outras entram como o contato.</span>}
    </div>
  )
}

function Choice({ selected, onClick, children }: { selected: boolean; onClick: () => void; children: string }) {
  return (
    <button
      type="button"
      aria-pressed={selected}
      onClick={onClick}
      className={cn(
        'rounded-full border px-3 py-0.5 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
        selected ? 'border-neutral-900 bg-neutral-900 text-white' : 'border-neutral-200 bg-white text-neutral-700 hover:border-neutral-400',
      )}
    >
      {children}
    </button>
  )
}
