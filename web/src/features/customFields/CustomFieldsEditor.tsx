import { useState, type KeyboardEvent } from 'react'
import { PlusIcon, Trash2Icon } from 'lucide-react'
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
import { Input } from '@/components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Switch } from '@/components/ui/switch'
import { useCreateCustomField, useDeleteCustomField, useUpdateCustomField } from './queries'
import { customFieldTypeLabels, type CustomField, type CustomFieldType } from './types'

function parseOptions(text: string) {
  return text
    .split(',')
    .map((option) => option.trim())
    .filter((option) => option.length > 0)
}

export function CustomFieldsEditor({ projectId, fields }: { projectId: number; fields: CustomField[] }) {
  const ordered = [...fields].sort((a, b) => a.order - b.order)

  return (
    <div className="overflow-hidden rounded-xl border border-neutral-200">
      {ordered.length > 0 && (
        <ul className="divide-y divide-neutral-100">
          {ordered.map((field) => (
            <CustomFieldRow key={field.id} projectId={projectId} field={field} />
          ))}
        </ul>
      )}
      <AddCustomFieldRow projectId={projectId} hasFields={ordered.length > 0} />
    </div>
  )
}

function CustomFieldRow({ projectId, field }: { projectId: number; field: CustomField }) {
  const updateField = useUpdateCustomField(projectId)
  const deleteField = useDeleteCustomField(projectId)
  const [label, setLabel] = useState(field.label)
  const [optionsText, setOptionsText] = useState(field.options.join(', '))
  const [confirmingDelete, setConfirmingDelete] = useState(false)

  function save(patch: Partial<{ label: string; options: string[]; required: boolean }>) {
    updateField.mutate(
      { fieldId: field.id, input: { label: field.label, options: field.options, required: field.required, ...patch } },
      {
        onError: () => {
          setLabel(field.label)
          setOptionsText(field.options.join(', '))
        },
      },
    )
  }

  function commitLabel() {
    const trimmed = label.trim()
    if (trimmed.length === 0) return setLabel(field.label)
    if (trimmed !== field.label) save({ label: trimmed })
  }

  function commitOptions() {
    const options = parseOptions(optionsText)
    if (options.join('|') !== field.options.join('|')) save({ options })
  }

  return (
    <li className="grid gap-2 px-4 py-3">
      <div className="flex items-center gap-3">
        <input
          value={label}
          onChange={(event) => setLabel(event.target.value)}
          onBlur={commitLabel}
          onKeyDown={blurOnEnter}
          aria-label="Nome do campo"
          maxLength={120}
          className="min-w-0 flex-1 rounded-md bg-transparent px-1.5 py-1 text-sm font-medium text-neutral-900 outline-none hover:bg-neutral-50 focus:bg-neutral-50 focus:ring-1 focus:ring-neutral-200"
        />
        <Badge variant="secondary" className="font-normal text-neutral-500">
          {customFieldTypeLabels[field.type]}
        </Badge>
        <label className="flex items-center gap-2 text-xs text-neutral-500">
          <Switch checked={field.required} onCheckedChange={(required) => save({ required })} size="sm" />
          Obrigatório
        </label>
        <Button variant="ghost" size="icon-sm" className="text-neutral-400 hover:text-red-600" aria-label={`Remover ${field.label}`} onClick={() => setConfirmingDelete(true)}>
          <Trash2Icon />
        </Button>
      </div>

      {field.type === 'Select' && (
        <input
          value={optionsText}
          onChange={(event) => setOptionsText(event.target.value)}
          onBlur={commitOptions}
          onKeyDown={blurOnEnter}
          aria-label={`Opções de ${field.label}`}
          placeholder="Opções separadas por vírgula"
          className="ml-1.5 rounded-md bg-neutral-50 px-2 py-1 text-xs text-neutral-600 outline-none focus:ring-1 focus:ring-neutral-200"
        />
      )}

      <AlertDialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Remover o campo “{field.label}”?</AlertDialogTitle>
            <AlertDialogDescription>
              Os valores preenchidos nesse campo em todos os contatos do projeto serão apagados.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancelar</AlertDialogCancel>
            <AlertDialogAction variant="destructive" onClick={() => deleteField.mutate(field.id)}>
              Remover campo
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </li>
  )
}

function AddCustomFieldRow({ projectId, hasFields }: { projectId: number; hasFields: boolean }) {
  const createField = useCreateCustomField(projectId)
  const [label, setLabel] = useState('')
  const [type, setType] = useState<CustomFieldType>('Text')
  const [optionsText, setOptionsText] = useState('')
  const canSubmit = label.trim().length > 0 && (type !== 'Select' || parseOptions(optionsText).length > 0)

  function submit() {
    if (!canSubmit) return
    createField.mutate(
      { label: label.trim(), type, options: type === 'Select' ? parseOptions(optionsText) : [], required: false },
      {
        onSuccess: () => {
          setLabel('')
          setOptionsText('')
        },
      },
    )
  }

  function submitOnEnter(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Enter') {
      event.preventDefault()
      submit()
    }
  }

  return (
    <div className={`grid gap-2 bg-neutral-50/50 px-4 py-3 ${hasFields ? 'border-t border-neutral-100' : ''}`}>
      <div className="flex items-center gap-2">
        <PlusIcon className="size-4 shrink-0 text-neutral-300" />
        <Input
          value={label}
          onChange={(event) => setLabel(event.target.value)}
          onKeyDown={submitOnEnter}
          placeholder="Novo campo (ex.: Área de atuação)"
          maxLength={120}
          className="h-8 flex-1 bg-white"
        />
        <Select value={type} onValueChange={(value) => setType(value as CustomFieldType)}>
          <SelectTrigger size="sm" className="w-36 bg-white">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {Object.entries(customFieldTypeLabels).map(([value, text]) => (
              <SelectItem key={value} value={value}>
                {text}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        <Button size="sm" onClick={submit} disabled={!canSubmit || createField.isPending}>
          Adicionar
        </Button>
      </div>
      {type === 'Select' && (
        <Input
          value={optionsText}
          onChange={(event) => setOptionsText(event.target.value)}
          onKeyDown={submitOnEnter}
          placeholder="Opções separadas por vírgula (ex.: Família, Trabalhista, Cível)"
          className="ml-6 h-8 w-[calc(100%-1.5rem)] bg-white text-xs"
        />
      )}
    </div>
  )
}

function blurOnEnter(event: KeyboardEvent<HTMLInputElement>) {
  if (event.key === 'Enter') event.currentTarget.blur()
}
