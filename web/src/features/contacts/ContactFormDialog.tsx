import { useState, type FormEvent, type ReactNode } from 'react'
import { Trash2Icon } from 'lucide-react'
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
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Textarea } from '@/components/ui/textarea'
import { CustomFieldInput } from '@/features/customFields/CustomFieldInput'
import type { CustomField } from '@/features/customFields/types'
import { splitStages } from '@/features/stages/pipeline'
import type { Stage } from '@/features/stages/types'
import { useCreateContact, useDeleteContact, useUpdateContact } from './queries'
import type { Contact, ContactInput } from './types'

type ContactFormDialogProps = {
  projectId: number
  stages: Stage[]
  customFields: CustomField[]
  contact: Contact | null
  open: boolean
  onOpenChange: (open: boolean) => void
  onDeleted?: () => void
}

export function ContactFormDialog(props: ContactFormDialogProps) {
  return (
    <Dialog open={props.open} onOpenChange={props.onOpenChange}>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-xl">
        {props.open && <ContactForm key={props.contact?.id ?? 'new'} {...props} />}
      </DialogContent>
    </Dialog>
  )
}

function toInput(contact: Contact | null): ContactInput {
  return {
    name: contact?.name ?? '',
    company: contact?.company ?? '',
    phone: contact?.phone ?? '',
    email: contact?.email ?? '',
    instagram: contact?.instagram ? `@${contact.instagram}` : '',
    source: contact?.source ?? '',
    notes: contact?.notes ?? '',
    customFields: { ...(contact?.customFields ?? {}) },
  }
}

function ContactForm({ projectId, stages, customFields, contact, onOpenChange, onDeleted }: ContactFormDialogProps) {
  const isNew = contact === null
  const { normalStages, exitStages } = splitStages(stages)
  const [input, setInput] = useState<ContactInput>(() => toInput(contact))
  const [stageId, setStageId] = useState<number>(contact?.stageId ?? normalStages[0]?.id)
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const createContact = useCreateContact(projectId)
  const updateContact = useUpdateContact(projectId)
  const deleteContact = useDeleteContact(projectId)
  const pending = createContact.isPending || updateContact.isPending

  function setField<K extends keyof ContactInput>(key: K, value: ContactInput[K]) {
    setInput((current) => ({ ...current, [key]: value }))
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const onSuccess = () => {
      toast.success(isNew ? 'Contato adicionado' : 'Contato atualizado')
      onOpenChange(false)
    }
    if (isNew) createContact.mutate({ ...input, stageId }, { onSuccess })
    else updateContact.mutate({ contactId: contact.id, input }, { onSuccess })
  }

  function handleDelete() {
    if (!contact) return
    deleteContact.mutate(contact.id, {
      onSuccess: () => {
        toast.success(`"${contact.name}" excluído`)
        onOpenChange(false)
        onDeleted?.()
      },
    })
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-6">
      <DialogHeader>
        <DialogTitle>{isNew ? 'Novo contato' : contact.name}</DialogTitle>
      </DialogHeader>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Nome" htmlFor="contact-name" className="sm:col-span-2">
          <Input id="contact-name" autoFocus={isNew} value={input.name} onChange={(e) => setField('name', e.target.value)} maxLength={160} />
        </Field>
        <Field label="Empresa" htmlFor="contact-company">
          <Input id="contact-company" value={input.company} onChange={(e) => setField('company', e.target.value)} maxLength={160} />
        </Field>
        <Field label="Origem" htmlFor="contact-source">
          <Input id="contact-source" value={input.source} onChange={(e) => setField('source', e.target.value)} placeholder="Indicação, Instagram…" maxLength={120} />
        </Field>
        <Field label="Telefone" htmlFor="contact-phone">
          <Input id="contact-phone" type="tel" value={input.phone} onChange={(e) => setField('phone', e.target.value)} maxLength={40} />
        </Field>
        <Field label="E-mail" htmlFor="contact-email">
          <Input id="contact-email" type="email" value={input.email} onChange={(e) => setField('email', e.target.value)} maxLength={200} />
        </Field>
        <Field label="Instagram" htmlFor="contact-instagram">
          <Input id="contact-instagram" value={input.instagram} onChange={(e) => setField('instagram', e.target.value)} placeholder="@usuario ou link do perfil" maxLength={100} />
        </Field>
        {isNew && (
          <Field label="Etapa inicial" htmlFor="contact-stage">
            <Select value={String(stageId)} onValueChange={(value) => setStageId(Number(value))}>
              <SelectTrigger id="contact-stage" className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {[...normalStages, ...exitStages].map((stage) => (
                  <SelectItem key={stage.id} value={String(stage.id)}>
                    <span className="size-2 rounded-full" style={{ backgroundColor: stage.color }} />
                    {stage.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>
        )}
      </div>

      {customFields.length > 0 && (
        <div className="grid gap-4">
          <div className="flex items-center gap-3">
            <span className="text-xs font-medium tracking-wide text-neutral-400 uppercase">Campos do projeto</span>
            <span className="h-px flex-1 bg-neutral-100" />
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            {customFields.map((field) => (
              <Field key={field.id} label={field.required ? `${field.label} *` : field.label} htmlFor={`custom-${field.key}`}>
                <CustomFieldInput
                  id={`custom-${field.key}`}
                  field={field}
                  value={input.customFields[field.key]}
                  onChange={(value) => setField('customFields', { ...input.customFields, [field.key]: value })}
                />
              </Field>
            ))}
          </div>
        </div>
      )}

      <Field label="Observações" htmlFor="contact-notes">
        <Textarea id="contact-notes" value={input.notes} onChange={(e) => setField('notes', e.target.value)} rows={3} maxLength={4000} />
      </Field>

      <DialogFooter className="items-center sm:justify-between">
        {!isNew ? (
          <Button type="button" variant="ghost" className="text-red-600 hover:bg-red-50 hover:text-red-700" onClick={() => setConfirmingDelete(true)}>
            <Trash2Icon /> Excluir
          </Button>
        ) : (
          <span />
        )}
        <div className="flex gap-2">
          <Button type="button" variant="ghost" onClick={() => onOpenChange(false)}>
            Cancelar
          </Button>
          <Button type="submit" disabled={pending || input.name.trim().length === 0}>
            {isNew ? 'Adicionar contato' : 'Salvar'}
          </Button>
        </div>
      </DialogFooter>

      {!isNew && (
        <AlertDialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle>Excluir “{contact.name}”?</AlertDialogTitle>
              <AlertDialogDescription>
                As interações e o histórico de etapas deste contato também serão apagados. Essa ação não pode ser desfeita.
              </AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel>Cancelar</AlertDialogCancel>
              <AlertDialogAction variant="destructive" onClick={handleDelete} disabled={deleteContact.isPending}>
                Excluir contato
              </AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      )}
    </form>
  )
}

function Field({ label, htmlFor, className, children }: { label: string; htmlFor: string; className?: string; children: ReactNode }) {
  return (
    <div className={`grid gap-1.5 ${className ?? ''}`}>
      <Label htmlFor={htmlFor} className="text-neutral-600">
        {label}
      </Label>
      {children}
    </div>
  )
}
