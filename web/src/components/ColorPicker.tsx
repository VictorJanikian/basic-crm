import { CheckIcon } from 'lucide-react'
import { colorPalette } from '@/lib/colors'
import { cn } from '@/lib/utils'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'

type ColorSwatchesProps = {
  value: string
  onChange: (color: string) => void
}

export function ColorSwatches({ value, onChange }: ColorSwatchesProps) {
  return (
    <div className="grid w-fit grid-cols-6 gap-2.5">
      {colorPalette.map((color) => {
        const selected = color.value === value.toLowerCase()
        return (
          <button
            key={color.value}
            type="button"
            title={color.name}
            aria-label={color.name}
            aria-pressed={selected}
            onClick={() => onChange(color.value)}
            className={cn(
              'flex size-7 items-center justify-center rounded-full transition-transform hover:scale-110 focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:outline-none',
              selected && 'ring-2 ring-offset-2',
            )}
            style={{ backgroundColor: color.value, ['--tw-ring-color' as string]: color.value }}
          >
            {selected && <CheckIcon className="size-3.5 text-white" strokeWidth={3} />}
          </button>
        )
      })}
    </div>
  )
}

type ColorDotPickerProps = ColorSwatchesProps & {
  label: string
}

export function ColorDotPicker({ value, onChange, label }: ColorDotPickerProps) {
  return (
    <Popover>
      <PopoverTrigger asChild>
        <button
          type="button"
          aria-label={label}
          className="size-4 shrink-0 rounded-full ring-offset-2 transition-transform hover:scale-125 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          style={{ backgroundColor: value }}
        />
      </PopoverTrigger>
      <PopoverContent className="w-auto p-3" align="start">
        <ColorSwatches value={value} onChange={onChange} />
      </PopoverContent>
    </Popover>
  )
}
