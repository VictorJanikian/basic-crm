import { Input } from '@/components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import type { CustomFieldValue } from '@/features/contacts/types'
import type { CustomField } from './types'

const emptyOption = '__empty__'

type CustomFieldInputProps = {
  id: string
  field: CustomField
  value: CustomFieldValue | null | undefined
  onChange: (value: CustomFieldValue | null) => void
}

export function CustomFieldInput({ id, field, value, onChange }: CustomFieldInputProps) {
  switch (field.type) {
    case 'Select':
      return (
        <OptionSelect
          id={id}
          options={field.options.map((option) => ({ value: option, label: option }))}
          value={value === null || value === undefined ? null : String(value)}
          onChange={onChange}
        />
      )
    case 'Bool':
      return (
        <OptionSelect
          id={id}
          options={[
            { value: 'true', label: 'Sim' },
            { value: 'false', label: 'Não' },
          ]}
          value={value === null || value === undefined ? null : String(value)}
          onChange={(selected) => onChange(selected === null ? null : selected === 'true')}
        />
      )
    case 'Number':
      return (
        <Input
          id={id}
          inputMode="decimal"
          value={value === null || value === undefined ? '' : String(value)}
          onChange={(event) => onChange(event.target.value)}
          placeholder="0"
        />
      )
    case 'Date':
      return <Input id={id} type="date" value={value ? String(value) : ''} onChange={(event) => onChange(event.target.value)} />
    case 'Url':
      return <Input id={id} value={value ? String(value) : ''} onChange={(event) => onChange(event.target.value)} placeholder="exemplo.com.br" />
    default:
      return <Input id={id} value={value ? String(value) : ''} onChange={(event) => onChange(event.target.value)} />
  }
}

type OptionSelectProps = {
  id: string
  options: { value: string; label: string }[]
  value: string | null
  onChange: (value: string | null) => void
}

function OptionSelect({ id, options, value, onChange }: OptionSelectProps) {
  return (
    <Select value={value ?? emptyOption} onValueChange={(selected) => onChange(selected === emptyOption ? null : selected)}>
      <SelectTrigger id={id} className="w-full">
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        <SelectItem value={emptyOption}>
          <span className="text-neutral-400">Não informado</span>
        </SelectItem>
        {options.map((option) => (
          <SelectItem key={option.value} value={option.value}>
            {option.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  )
}
