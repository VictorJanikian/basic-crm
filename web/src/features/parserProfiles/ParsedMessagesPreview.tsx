import { formatWallClock } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { ParsedMessage } from './types'

const visibleLimit = 30

export function ParsedMessagesPreview({ messages }: { messages: ParsedMessage[] }) {
  if (messages.length === 0) return <p className="text-sm text-neutral-500">Nenhuma mensagem encontrada.</p>

  const hidden = messages.length - visibleLimit
  return (
    <div className="grid gap-2">
      <ol className="grid max-h-80 gap-1.5 overflow-y-auto rounded-xl bg-neutral-50 p-3">
        {messages.slice(0, visibleLimit).map((message, index) => (
          <li key={index} className={cn('flex flex-col gap-0.5', message.sender === 'Me' && 'items-end')}>
            <span className="px-1 text-[11px] text-neutral-500">
              {senderLabel(message)}
              {message.sentAt && <span className="tabular-nums"> · {formatWallClock(message.sentAt)}</span>}
            </span>
            <p
              className={cn(
                'max-w-[85%] rounded-2xl px-3 py-1.5 text-sm break-words whitespace-pre-wrap',
                message.sender === 'Me' ? 'bg-neutral-900 text-white' : 'bg-white text-neutral-900 ring-1 ring-neutral-200',
                message.sender === null && 'ring-amber-300',
              )}
            >
              {message.text}
            </p>
          </li>
        ))}
      </ol>
      {hidden > 0 && <p className="text-xs text-neutral-500">E mais {hidden} mensagem(ns).</p>}
    </div>
  )
}

function senderLabel(message: ParsedMessage) {
  if (message.sender === 'Me') return 'Eu'
  if (message.senderName) return message.senderName
  return message.sender === 'Contact' ? 'Contato' : 'Quem enviou? (você escolhe ao registrar)'
}
