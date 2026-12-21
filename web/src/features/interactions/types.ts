export type InteractionChannel = 'WhatsApp' | 'Instagram' | 'Email' | 'Call' | 'Meeting' | 'Other'
export type MessageSender = 'Me' | 'Contact'

export const channelLabels: Record<InteractionChannel, string> = {
  WhatsApp: 'WhatsApp',
  Instagram: 'Instagram',
  Email: 'E-mail',
  Call: 'Ligação',
  Meeting: 'Reunião',
  Other: 'Outro',
}

export type Message = { id: number; sender: MessageSender; sentAt: string | null; text: string }

export type Interaction = {
  id: number
  contactId: number
  channel: InteractionChannel
  occurredAt: string
  summary: string | null
  rawText: string | null
  createdAt: string
  messages: Message[]
}

export type MessageInput = { sender: MessageSender | null; sentAt: string | null; text: string }

export type InteractionInput = {
  channel: InteractionChannel
  occurredAt: string | null
  summary: string
  rawText: string | null
  messages: MessageInput[]
}

export type ConversationPreview = {
  format: 'WhatsApp' | 'InstagramWeb' | 'Generic'
  profileName: string | null
  suggestedChannel: InteractionChannel | null
  messages: { sender: MessageSender | null; senderName: string | null; sentAt: string | null; text: string }[]
  senderNames: string[]
  warnings: string[]
}

export type StageTransition = {
  id: number
  fromStageId: number | null
  fromStageName: string | null
  toStageId: number | null
  toStageName: string
  at: string
  interactionId: number | null
}

export type ContactHistory = { interactions: Interaction[]; transitions: StageTransition[] }

export type RecentInteraction = {
  id: number
  contactId: number
  contactName: string
  stageId: number
  channel: InteractionChannel
  occurredAt: string
  summary: string | null
  lastSender: MessageSender | null
  lastText: string | null
  messageCount: number
}
