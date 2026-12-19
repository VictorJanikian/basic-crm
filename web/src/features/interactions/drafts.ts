import type { MessageInput, MessageSender } from './types'

export type MessageDraft = MessageInput & { id: string; senderName: string | null }

type DraftSource = MessageInput & { senderName?: string | null }

export function createDraft(source: DraftSource): MessageDraft {
  return { id: crypto.randomUUID(), sender: source.sender, senderName: source.senderName ?? null, sentAt: source.sentAt, text: source.text }
}

export function toMessageInputs(drafts: MessageDraft[]): MessageInput[] {
  return drafts.map(({ sender, sentAt, text }) => ({ sender, sentAt, text }))
}

export function oppositeSender(sender: MessageSender | null): MessageSender {
  return sender === 'Me' ? 'Contact' : 'Me'
}

export function assignRange(drafts: MessageDraft[], from: number, to: number, sender: MessageSender | null) {
  const [start, end] = from <= to ? [from, to] : [to, from]
  return drafts.map((draft, index) => (index >= start && index <= end ? { ...draft, sender } : draft))
}

export function assignByName(drafts: MessageDraft[], myName: string | null): MessageDraft[] {
  return drafts.map((draft) =>
    draft.senderName === null ? draft : { ...draft, sender: draft.senderName === myName ? 'Me' : 'Contact' },
  )
}

export function updateDraft(drafts: MessageDraft[], id: string, changes: Partial<MessageInput>) {
  return drafts.map((draft) => (draft.id === id ? { ...draft, ...changes } : draft))
}

export function removeDraft(drafts: MessageDraft[], id: string) {
  return drafts.filter((draft) => draft.id !== id)
}

export function insertAfter(drafts: MessageDraft[], index: number, draft: MessageDraft) {
  return [...drafts.slice(0, index + 1), draft, ...drafts.slice(index + 1)]
}

export function joinWithPrevious(drafts: MessageDraft[], index: number) {
  const previous = drafts[index - 1]
  const joined = { ...previous, sender: previous.sender ?? drafts[index].sender, text: `${previous.text}\n${drafts[index].text}` }
  return [...drafts.slice(0, index - 1), joined, ...drafts.slice(index + 1)]
}

export function splitDraft(drafts: MessageDraft[], index: number, firstText: string, secondText: string) {
  const original = drafts[index]
  const first = { ...original, text: firstText }
  const second = { ...original, id: crypto.randomUUID(), text: secondText }
  return [...drafts.slice(0, index), first, second, ...drafts.slice(index + 1)]
}

/** Desfaz uma marcação de horário que, na verdade, era alguém respondendo só o horário. */
export function turnTimeIntoMessage(drafts: MessageDraft[], index: number) {
  const time = drafts[index].sentAt
  if (!time) return drafts

  const previousTime = drafts[index - 1]?.sentAt ?? null
  let end = index
  while (end < drafts.length && drafts[end].sentAt === time) end++

  const answer = createDraft({ sender: null, sentAt: previousTime, text: time.slice(11, 16) })
  const redated = drafts.slice(index, end).map((draft) => ({ ...draft, sentAt: previousTime }))
  return [...drafts.slice(0, index), answer, ...redated, ...drafts.slice(end)]
}
