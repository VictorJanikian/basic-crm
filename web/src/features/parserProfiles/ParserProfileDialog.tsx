import { useState, type FormEvent } from 'react'
import { FlaskConicalIcon } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Textarea } from '@/components/ui/textarea'
import { ParsedMessagesPreview } from './ParsedMessagesPreview'
import { useSaveParserProfile, useTestParserProfile } from './queries'
import { formatLabels, type ParserFormat, type ParserProfile } from './types'

const groupHelp: Record<ParserFormat, { required: string; optional?: string; explanation: string }> = {
  WhatsApp: {
    required: 'date, time, sender, text',
    explanation:
      'O padrão reconhece a linha que abre cada mensagem. As linhas seguintes que não casam com ele são a continuação da mensagem de cima. Sem o grupo “sender”, a linha é tratada como aviso do sistema e ignorada.',
  },
  InstagramWeb: {
    required: 'time',
    optional: 'date, day, month, year, weekday, relative',
    explanation:
      'O padrão reconhece as linhas de horário que ficam entre as mensagens. Todo o resto vira mensagem, com o horário da linha acima dela.',
  },
}

type ParserProfileDialogProps = {
  profile: ParserProfile | null
  open: boolean
  onOpenChange: (open: boolean) => void
}

export function ParserProfileDialog({ profile, open, onOpenChange }: ParserProfileDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-2xl">
        {open && <ProfileForm key={profile?.id ?? 'new'} profile={profile} onDone={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

function ProfileForm({ profile, onDone }: { profile: ParserProfile | null; onDone: () => void }) {
  const save = useSaveParserProfile()
  const test = useTestParserProfile()
  const [name, setName] = useState(profile?.name ?? '')
  const [format, setFormat] = useState<ParserFormat>(profile?.format ?? 'WhatsApp')
  const [pattern, setPattern] = useState(profile?.pattern ?? '')
  const [dateFormat, setDateFormat] = useState(profile?.dateFormat ?? 'd/M/yyyy;d/M/yy')
  const [sample, setSample] = useState('')
  const help = groupHelp[format]

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate(
      { id: profile?.id ?? null, input: { name: name.trim(), format, pattern, dateFormat: dateFormat.trim() || null, enabled: profile?.enabled ?? true } },
      {
        onSuccess: () => {
          toast.success(profile ? 'Formato atualizado' : 'Formato criado')
          onDone()
        },
      },
    )
  }

  function handleTest() {
    test.mutate({ format, pattern, dateFormat: dateFormat.trim() || null, text: sample })
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      <DialogHeader>
        <DialogTitle>{profile ? `Editar “${profile.name}”` : 'Novo formato de conversa'}</DialogTitle>
        <DialogDescription>
          Ensina o sistema a ler um jeito novo de conversa colada, usando uma expressão regular (.NET).
        </DialogDescription>
      </DialogHeader>

      <div className="grid gap-4 sm:grid-cols-[1fr_12rem]">
        <div className="grid gap-2">
          <Label htmlFor="profile-name">Nome</Label>
          <Input id="profile-name" value={name} onChange={(event) => setName(event.target.value)} maxLength={120} />
        </div>
        <div className="grid gap-2">
          <Label>Tipo</Label>
          <Select value={format} onValueChange={(value) => setFormat(value as ParserFormat)}>
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {(['WhatsApp', 'InstagramWeb'] as const).map((value) => (
                <SelectItem key={value} value={value}>
                  {formatLabels[value]}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
      </div>

      <div className="grid gap-2">
        <Label htmlFor="profile-pattern">Padrão</Label>
        <Textarea
          id="profile-pattern"
          value={pattern}
          onChange={(event) => setPattern(event.target.value)}
          className="min-h-24 font-mono text-xs"
          spellCheck={false}
          maxLength={4000}
        />
        <div className="grid gap-1 text-xs text-neutral-500">
          <p>{help.explanation}</p>
          <p>
            Grupos obrigatórios: <code className="text-neutral-700">{help.required}</code>
            {help.optional && (
              <>
                {' · '}opcionais: <code className="text-neutral-700">{help.optional}</code>
              </>
            )}
          </p>
        </div>
      </div>

      <div className="grid gap-2">
        <Label htmlFor="profile-date-format">Formatos de data</Label>
        <Input
          id="profile-date-format"
          value={dateFormat}
          onChange={(event) => setDateFormat(event.target.value)}
          className="font-mono text-xs"
          spellCheck={false}
        />
        <p className="text-xs text-neutral-500">
          Separados por “;”. O primeiro que servir para todas as datas da conversa é o usado. Ex.: d/M/yyyy;M/d/yyyy
        </p>
      </div>

      <div className="grid gap-3 rounded-xl border border-neutral-200 p-4">
        <div className="flex items-center justify-between gap-3">
          <Label htmlFor="profile-sample">Testar com um texto</Label>
          <Button type="button" variant="outline" size="sm" onClick={handleTest} disabled={!sample.trim() || !pattern.trim() || test.isPending}>
            <FlaskConicalIcon /> Testar
          </Button>
        </div>
        <Textarea
          id="profile-sample"
          value={sample}
          onChange={(event) => setSample(event.target.value)}
          placeholder="Cole aqui um trecho de conversa"
          className="min-h-24 text-sm"
        />
        <TestResult test={test} />
      </div>

      <DialogFooter>
        <Button type="button" variant="ghost" onClick={onDone}>
          Cancelar
        </Button>
        <Button type="submit" disabled={!name.trim() || !pattern.trim() || save.isPending}>
          {profile ? 'Salvar alterações' : 'Criar formato'}
        </Button>
      </DialogFooter>
    </form>
  )
}

function TestResult({ test }: { test: ReturnType<typeof useTestParserProfile> }) {
  if (test.isError) return <p className="text-sm text-red-600">{test.error.message}</p>
  if (!test.data) return null

  const { recognizedLines, totalLines, messages, warnings } = test.data
  return (
    <div className="grid gap-2">
      <p className="text-sm text-neutral-700">
        {recognizedLines} de {totalLines} linha(s) reconhecida(s) · {messages.length} mensagem(ns)
      </p>
      {warnings.map((warning) => (
        <p key={warning} className="text-xs text-amber-700">
          {warning}
        </p>
      ))}
      <ParsedMessagesPreview messages={messages} />
    </div>
  )
}
